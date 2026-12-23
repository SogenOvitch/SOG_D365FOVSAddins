using Microsoft.Dynamics.AX.Metadata.Core.MetaModel;
using Microsoft.Dynamics.AX.Metadata.Extensions.MetaModel;
using Microsoft.Dynamics.AX.Metadata.MetaModel;
using Microsoft.Dynamics.AX.Metadata.Patterns;
using Microsoft.Dynamics.AX.Metadata.Storage;
using D365Addins.SharedUtils;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;

namespace D365Addins.AutoFillPatternDesign
{
    /// <summary>
    /// Fills a node of a form with a pattern: the form's Design with a form pattern, or a container control with a
    /// subpattern; in a form extension, a container control the extension adds. Works on the metadata
    /// (<see cref="AxForm"/>, <see cref="AxFormExtension"/>), then writes it to disk and reloads the designer.
    /// </summary>
    public static class FormService
    {
        /// <summary>
        /// The control names of the form and its extensions, the new ones included: control names are unique across a
        /// form and all its extensions.
        /// </summary>
        private static ISet<string> TakenNames { get; set; }
        private static bool AddOptional { get; set; }
        /// <summary>Put in front of every new control name; empty for none.</summary>
        private static string NamePrefix { get; set; }

        /// <summary>A node left out of pattern checks: not a pattern to offer, nor one to analyze.</summary>
        private const string CustomPattern = "Custom";

        /// <summary>
        /// The patterns a node can take, one per friendly name, as Visual Studio's Apply Pattern offers them
        /// (<c>CommandService.AppendPatternCommands</c>):
        /// <list type="bullet">
        /// <item>a part of a container's pattern: the active subpatterns that part lists, none if it lists none;</item>
        /// <item>otherwise the patterns for its type: the form patterns for the Design, none for a tab, a grid...</item>
        /// </list>
        /// </summary>
        /// <param name="part">What <see cref="PartOf"/> gives for the node.</param>
        public static IList<Pattern> PatternsFor(IPatternable target, PatternPart part = null)
        {
            var patterns = part == null
                ? MetaModelUtils.PatternFactory.GetPatternsForTarget(target)
                : part.Node.SubPatterns
                    .Where(x => x != CustomPattern)
                    .SelectMany(x => MetaModelUtils.PatternFactory.GetPatternsByName(x, throwOnError: false) ?? new List<Pattern>())
                    .Where(x => x.Active);

            return patterns
                .GroupBy(x => x.FriendlyName)
                .Select(x => x.First())
                .ToList();
        }

        /// <summary>
        /// The part <paramref name="target"/> is in the pattern of a container, as Visual Studio works it out
        /// (<c>PatternHelper.ApplyPatternParts</c>): <see cref="PatternAnalyzer.TestPattern"/> on the container, then
        /// the node whose result holds the target. The nearest container with a pattern that holds it; null when there
        /// is none, and for the Design.
        /// </summary>
        /// <param name="design">The Design the target is shown in: see <see cref="DesignOf"/>.</param>
        public static PatternPart PartOf(AxFormDesign design, IPatternable target)
        {
            var containers = new List<IPatternable>();
            if (design == null || ReferenceEquals(target, design) || !FindPath(design, target.Name, containers))
            {
                return null;
            }

            for (int i = containers.Count - 1; i >= 0; i--)
            {
                var container = containers[i];
                if (string.IsNullOrEmpty(container.Pattern) || container.Pattern == CustomPattern) continue;

                var pattern = MetaModelUtils.PatternFactory.GetPatternByName(container.Pattern,
                    string.IsNullOrEmpty(container.PatternVersion) ? "1.0" : container.PatternVersion, throwOnError: false);
                if (pattern == null) continue;

                var node = NodeOf(new PatternAnalyzer().TestPattern(container, pattern), target.Name);
                if (node != null) return new PatternPart(container, pattern, node);
            }
            return null;
        }

        /// <summary>
        /// The Design as the designer of <paramref name="element"/> shows it. A form's own; for a form extension, a copy
        /// of the base form's with every extension of the form applied, <paramref name="element"/> as given (unsaved
        /// changes included) and the others as on disk.
        /// </summary>
        /// <param name="formName">The form, or the form the extension extends.</param>
        public static AxFormDesign DesignOf(ISingleKeyedMetadata<string> element, string formName)
        {
            if (element is AxForm form) return form.Design;

            var extension = (AxFormExtension)element;
            // A copy: applying an extension changes the form it is applied to.
            var merged = MetaModelUtils.MetaModelService.GetForm(formName)?.MakeCopy();
            if (merged == null) return null;

            foreach (string name in ExtensionUtils.NamesOf(MetaModelUtils.MetadataProvider.FormExtensions, formName))
            {
                var applied = string.Equals(name, extension.Name, StringComparison.OrdinalIgnoreCase)
                    ? extension
                    : MetaModelUtils.MetaModelService.GetFormExtension(name);

                if (applied != null)
                {
                    // Errors (a parent control gone...) leave that control out, as at run time.
                    merged.ApplyExtension(applied, out IList<string> _);
                }
            }
            return merged.Design;
        }

        /// <summary>
        /// The node of a form or form extension a pattern fills: the form's Design when <paramref name="controlName"/>
        /// is null, else the control of that name. In an extension, only a control the extension adds, at any depth:
        /// the base form's controls and Design are not its own. Null when there is none.
        /// </summary>
        public static IPatternable FindTarget(ISingleKeyedMetadata<string> element, string controlName)
        {
            if (element is AxForm form)
            {
                return controlName == null ? (IPatternable)form.Design : form.Design?.FindControlByName(controlName);
            }

            if (element is AxFormExtension extension && controlName != null && extension.Controls != null)
            {
                foreach (var extensionControl in extension.Controls)
                {
                    var found = Find(extensionControl.FormControl, controlName);
                    if (found != null) return found;
                }
            }
            return null;
        }

        /// <summary>
        /// Fills a node of the form or form extension open in a designer, then shows the result there:
        /// <list type="number">
        /// <item>saves the designer if it, or its X++ editor, has unsaved changes;</item>
        /// <item>reads the element from its file and fills the node (<see cref="Fill"/>);</item>
        /// <item>writes the file and reloads the designer, the node selected.</item>
        /// </list>
        /// </summary>
        /// <param name="formName">The form, or the form the extension extends.</param>
        /// <param name="controlName">The control to fill; null for the form's Design.</param>
        /// <param name="namePrefix">Put in front of every new control name; null or empty for none.</param>
        internal static void ApplyPattern(DesignerFile file, string formName, string controlName, Pattern pattern,
                                          bool addOptional = false, string namePrefix = null)
        {
            file.SaveUnsaved();

            var element = file.Read();
            var target = FindTarget(element, controlName)
                ?? throw new InvalidOperationException((controlName ?? "The Design") + " is not in " + element.Name +
                    " as saved.");

            Fill(target, pattern, () => FormControlNames.Taken(formName, element), addOptional, namePrefix);

            file.WriteAndReload(element);

            try
            {
                FormDesignerTree.Select(file.Root, controlName);
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is COMException)
            {
                // Only the selection: the fill is written and the designer shows it.
            }
        }

        /// <summary>
        /// Replaces the controls of <paramref name="target"/> by the pattern's nodes, the optional ones only when asked,
        /// sets the pattern on it, then fills the new containers with their subpatterns, recursively. Nothing is saved.
        /// </summary>
        /// <param name="target">The form's Design, or a container control.</param>
        /// <param name="namesLeft">
        /// The control names in use across the form and its extensions, asked once the target is cleared: the new
        /// names avoid them.
        /// </param>
        /// <param name="namePrefix">
        /// Put in front of every new control name, null or empty for none: in an extension, so that a control the
        /// base form gets later cannot take the same name.
        /// </param>
        public static void Fill(IPatternable target, Pattern pattern, Func<ISet<string>> namesLeft, bool addOptional = false,
                                string namePrefix = null)
        {
            var container = target as IFormControlCollection
                ?? throw new InvalidOperationException(target.Name + " holds no controls: no pattern can fill it.");

            AddOptional = addOptional;
            NamePrefix = namePrefix ?? string.Empty;

            // Remove the node's controls, then keep the names of those left elsewhere.
            container.Controls.Clear();
            TakenNames = namesLeft();

            // The pattern's nodes, recursively
            foreach (var patternSubNode in pattern.Root.SubNodes)
            {
                AddPatternNode(container, patternSubNode);
            }
            target.ApplyPattern(pattern);

            // The subpatterns of those nodes, their own nodes, recursively
            int index = 0;
            foreach (var patternSubNode in pattern.Root.SubNodes)
            {
                index = AddPatternNodeSubpatterns(container, index, patternSubNode);
            }
        }

        /// <summary>
        /// Whether a control of that name is under <paramref name="container"/>; <paramref name="path"/> then holds the
        /// containers from <paramref name="container"/> down to its parent.
        /// </summary>
        private static bool FindPath(IFormControlCollection container, string name, List<IPatternable> path)
        {
            path.Add((IPatternable)container);

            for (int i = 0; i < container.ControlCount(); i++)
            {
                var control = container.GetControl(i);
                if (string.Equals(control.Name, name, StringComparison.OrdinalIgnoreCase)) return true;

                if (control is IFormControlCollection children && FindPath(children, name, path)) return true;
            }

            path.RemoveAt(path.Count - 1);
            return false;
        }

        /// <summary>The pattern node of the control of that name, anywhere in a pattern analysis; null if it is not in it.</summary>
        private static PatternNode NodeOf(PatternResult result, string controlName)
        {
            if (result?.ChildResults == null) return null;

            foreach (var childResults in result.ChildResults.Values)
            {
                foreach (var child in childResults)
                {
                    if (child.Control != null && string.Equals(child.Control.Name, controlName, StringComparison.OrdinalIgnoreCase))
                    {
                        return child.Node;
                    }

                    var node = NodeOf(child, controlName);
                    if (node != null) return node;
                }
            }
            return null;
        }

        /// <summary>The control of that name: <paramref name="control"/> or one under it, at any depth.</summary>
        private static AxFormControl Find(AxFormControl control, string name)
        {
            if (control == null) return null;
            if (string.Equals(control.Name, name, StringComparison.OrdinalIgnoreCase)) return control;

            if (control is IFormControlCollection children)
            {
                for (int i = 0; i < children.ControlCount(); i++)
                {
                    var found = Find(children.GetControl(i), name);
                    if (found != null) return found;
                }
            }
            return null;
        }

        private static void AddPatternNode(IFormControlCollection formControlCollection, PatternNode patternNode)
        {
            if (patternNode.RequireOne == false && AddOptional == false)
            {
                return;
            }

            if (patternNode.IsOneOf == true)
            {
                patternNode = patternNode.SubNodes.FirstOrDefault();

                if (patternNode == null)
                {
                    return;
                }
            }

            var childFormControl = GetPatternNodeTypeInstance(patternNode);

            childFormControl.Name = GetUniqueName(childFormControl.GetType(), patternNode.Part, patternNode.FriendlyName);

            formControlCollection.AddControl(childFormControl);

            if (childFormControl is IFormControlCollection childFormControlWithChildren)
            {
                foreach (var patternSubNode in patternNode.SubNodes)
                {
                    AddPatternNode(childFormControlWithChildren, patternSubNode);
                }
            }
        }

        private static int AddPatternNodeSubpatterns(IFormControlCollection formControlCollection, int index, PatternNode patternNode)
        {
            if ((patternNode.RequireOne == false && AddOptional == false) ||
                formControlCollection.ControlCount() <= index)
            {
                return index;
            }

            AxFormControl childFormControl = formControlCollection.GetControl(index);

            if (childFormControl is IFormControlCollection childFormControlWithChildren)
            {
                int childIndex;

                if (patternNode.SubPatterns.Count() > 0 && childFormControl is IPatternable childFormControlPatternable)
                {
                    Pattern pattern = null;

                    var patterns = MetaModelUtils.PatternFactory.AllPatterns
                        .Where(x => x.Active == true &&
                            x.Category != "FormPatternGuideline" &&
                            patternNode.SubPatterns.Contains(x.Name))
                        .GroupBy(x => x.FriendlyName)
                        .Select(x => x.First());

                    if (patterns.Count() == 1)
                    {
                        pattern = patterns.First();
                    }
                    else if (patterns.Count() > 1)
                    {
                        var dialog = new PatternPickerSkipDialog(patterns.Select(x => x.FriendlyName),
                            patterns.First().FriendlyName,
                            AddOptional,
                            $"form control (name: {childFormControl.Name})");

                        dialog.ShowDialog();

                        if (dialog.State == ControlState.Ok)
                        {
                            pattern = MetaModelUtils.PatternFactory.AllPatterns
                                .First(x => x.Active == true &&
                                    x.Category != "FormPatternGuideline" &&
                                    x.FriendlyName == dialog.SelectedPattern);
                        }
                    }

                    if (pattern != null)
                    {
                        foreach (var patternSubNode in pattern.Root.SubNodes)
                        {
                            AddPatternNode(childFormControlWithChildren, patternSubNode);
                        }

                        childFormControlPatternable.ApplyPattern(pattern);

                        childIndex = 0;
                        foreach (var patternSubNode in pattern.Root.SubNodes)
                        {
                            childIndex = AddPatternNodeSubpatterns(childFormControlWithChildren, childIndex, patternSubNode);
                        }
                    }
                }

                childIndex = 0;
                foreach (var patternSubNode in patternNode.SubNodes)
                {
                    childIndex = AddPatternNodeSubpatterns(childFormControlWithChildren, childIndex, patternSubNode);
                }
            }

            return index + 1;
        }

        /// <summary>
        /// The prefix, then the node's part name, else its friendly name, else the control type; numbered if taken.
        /// </summary>
        private static string GetUniqueName(Type patternNodeType, string name, string friendlyName)
        {
            string wanted = name;

            if (string.IsNullOrEmpty(wanted) && !string.IsNullOrEmpty(friendlyName))
            {
                wanted = string.Concat(friendlyName.Where(c => !char.IsWhiteSpace(c)));
            }

            if (string.IsNullOrEmpty(wanted))
            {
                wanted = patternNodeType.Name;
            }

            string uniqueName = ExtensionUtils.UniqueName(NamePrefix + wanted, TakenNames);
            TakenNames.Add(uniqueName);

            return uniqueName;
        }

        private static AxFormControl GetPatternNodeTypeInstance(PatternNode patternNode)
        {
            AxFormControl ret;

            if (patternNode.Type == "Group")
            {
                ret = new AxFormGroupControl();
            }
            else if (patternNode.Type == "Grid")
            {
                ret = new AxFormGridControl();
            }
            else if (patternNode.Type == "ActionPane")
            {
                ret = new AxFormActionPaneControl();
            }
            else if (patternNode.Type == "Tab")
            {
                ret = new AxFormTabControl();
            }
            else if (patternNode.Type == "TabPage")
            {
                ret = new AxFormTabPageControl();
            }
            else if (patternNode.Type == "Button" ||
                patternNode.Type == "$Button")
            {
                ret = new AxFormButtonControl();
            }
            else if (patternNode.Type == "CommandButton")
            {
                ret = new AxFormCommandButtonControl();
            }
            else if (patternNode.Type == "DropDialogButton")
            {
                ret = new AxFormDropDialogButtonControl();
            }
            else if (patternNode.Type == "MenuButton")
            {
                ret = new AxFormMenuButtonControl();
            }
            else if (patternNode.Type == "MenuFunctionButton" ||
                patternNode.Type == "TileButtonControl")
            {
                ret = new AxFormMenuFunctionButtonControl();
            }
            else if (patternNode.Type == "RadioButton")
            {
                ret = new AxFormRadioButtonControl();
            }
            else if (patternNode.Type == "ActionPaneTab")
            {
                ret = new AxFormActionPaneTabControl();
            }
            else if (patternNode.Type == "ButtonGroup")
            {
                ret = new AxFormButtonGroupControl();
            }
            else if (patternNode.Type == "Container" ||
                patternNode.Type == "SysChart" ||
                patternNode.Type == "FormPartControl")
            {
                ret = new AxFormContainerControl();
            }
            else if (patternNode.Type == "ListBox" ||
                patternNode.Type == "$List")
            {
                ret = new AxFormListBoxControl();
            }
            else if (patternNode.Type == "ListView")
            {
                ret = new AxFormListViewControl();
            }
            else if (patternNode.Type == "StaticText")
            {
                ret = new AxFormStaticTextControl();
            }
            else if (patternNode.Type == "Tree")
            {
                ret = new AxFormTreeControl();
            }
            else if (patternNode.Type == "String" ||
                patternNode.Type == "$Field")
            {
                ret = new AxFormStringControl();
            }
            else if (patternNode.Type == "Image")
            {
                ret = new AxFormImageControl();
            }
            else
            {
                ret = new AxFormControl();
            }

            if (patternNode.Type == "QuickFilterControl" ||
                patternNode.Type == "TileButtonControl" ||
                patternNode.Type == "SysChart" ||
                patternNode.Type == "FormPartControl" ||
                patternNode.Type == "PowerBIControl")
            {
                ret.FormControlExtension = new AxFormControlExtension()
                {
                    Name = patternNode.Type
                };
            }

            return ret;
        }
    }
}
