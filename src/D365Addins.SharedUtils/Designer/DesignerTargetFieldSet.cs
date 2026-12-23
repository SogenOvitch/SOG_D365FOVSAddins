using System;
using System.Windows.Forms;

using WizardKit;
using WizardKit.Templates;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// The rows of a wizard started on a designer node that can refer to what the wizard creates, such as "Add button ?"
    /// on a form control, "Add to menu ?" on a menu or "Add field ?" on a table: a tick box, ticked to begin with, that
    /// says where the reference goes, and under it why it cannot go there for the project chosen, if so. Put on a page
    /// only when there is such a node (<see cref="MetaModelUtils.CurrentMenuItemTarget"/>,
    /// <see cref="MetaModelUtils.CurrentTableFieldTarget"/>).
    /// </summary>
    /// <typeparam name="TTarget">The kind of target, which makes the step adding the reference.</typeparam>
    public sealed class DesignerTargetFieldSet<TTarget> where TTarget : class, IDesignerTarget
    {
        private WizardPage _page;

        /// <summary>The user's choice, kept while the box is greyed out.</summary>
        private bool _wanted = true;

        public DesignerTargetFieldSet(TTarget target)
        {
            Target = target ?? throw new ArgumentNullException(nameof(target));
            AddBox = new CheckBox
            {
                Text = target.DisplayText,
                AutoSize = true,
                Checked = true,
                UseVisualStyleBackColor = true
            };
            AddBox.CheckedChanged += (s, e) =>
            {
                if (AddBox.Enabled) _wanted = AddBox.Checked;
            };

            // Anchored left and right by its row, it wraps within the field's width.
            ReasonLabel = new Label
            {
                AutoSize = true,
                ForeColor = WizardTheme.HintForeColor
            };
        }

        public TTarget Target { get; }

        public CheckBox AddBox { get; }

        /// <summary>Why the reference cannot go there, under the box; its row is hidden otherwise.</summary>
        public Label ReasonLabel { get; }

        /// <summary>Whether the reference is wanted and possible: the box is ticked.</summary>
        public bool Add => AddBox.Enabled && AddBox.Checked;

        /// <summary>
        /// Puts the rows in the page, right under its Project, and keeps them in step with the project chosen: the
        /// target may take the reference for a project in one model and not in another.
        /// </summary>
        public void InsertUnderProject(NameProjectLabelPage page)
        {
            InsertAfter(page, page.ProjectBox);

            Refresh(page.SelectedProject as D365Project);
            page.ProjectChanged += (s, e) => Refresh(page.SelectedProject as D365Project);
        }

        /// <summary>Puts the rows in the page, right under the row of <paramref name="field"/>.</summary>
        public void InsertAfter(WizardPage page, Control field)
        {
            _page = page;
            int index = ((TableLayoutPanel)field.Parent).GetRow(field) + 1;

            page.InsertFieldRow(index, Target.Caption, false, AddBox);
            // A tick box sits higher than a text box: the same nudge as OptionalTableFieldSet's.
            page.NudgeFieldTop(AddBox, 3);

            page.InsertFieldRow(index + 1, string.Empty, false, ReasonLabel);
            page.SetFieldRowVisible(ReasonLabel, false);
        }

        /// <summary>
        /// Greys the box out, unticked, with the reason under it, when the target cannot take the reference for a
        /// project of <paramref name="project"/>'s model; gives the user's choice back otherwise. No project: no
        /// reason yet, the page asks for one.
        /// </summary>
        public void Refresh(D365Project project)
        {
            var model = project?.ModelInfo?.AxModelInfo;
            string reason = model == null ? null : Target.CannotAddReason(model);

            AddBox.Enabled = reason == null;
            AddBox.Checked = reason == null && _wanted;

            ReasonLabel.Text = reason ?? string.Empty;
            _page?.SetFieldRowVisible(ReasonLabel, reason != null);
        }
    }
}
