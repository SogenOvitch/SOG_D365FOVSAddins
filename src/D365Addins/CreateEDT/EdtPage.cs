using D365Addins.SharedUtils;

using System;
using System.ComponentModel;
using System.Windows.Forms;

using WizardKit.Templates;

namespace D365Addins.CreateEDT
{
    /// <summary>
    /// The EDT itself: its kind (Type), the EDT it extends, and depending on the kind its string size (String) or its
    /// base enum (Enum). The Technical Name is shown disabled: it is the one entered on the first page, which the wizard
    /// copies in.
    ///
    /// <para>Front end only, like WizardKit's pages: the lookups, the values taken from Extends and the checks against
    /// the metadata are the wizard's (<see cref="SetupWizard"/>).</para>
    /// </summary>
    [DesignerCategory("Code")]
    internal sealed class EdtPage : MetadataPage
    {
        private const string EnumTypeCaption = "Enum type";
        private const string StringSizeCaption = "String size";

        private readonly InheritedField enumTypeField;
        private readonly InheritedField stringSizeField;

        public EdtPage() : base("Technical Name", true)
        {
            Caption = "Extended data type";
            Description = "Kind of the extended data type, the EDT it extends, and its string size or its base enum.";

            TechnicalNameBox.Enabled = false;

            TypeBox = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            foreach (EdtKind kind in ExtendedDataTypes.Kinds)
            {
                TypeBox.Items.Add(new KindItem(kind));
            }
            TypeBox.SelectedIndex = 0;
            // No required mark: a drop-down list always has a value, so it can never be empty.
            AddFieldRow("Type", false, TypeBox);

            ExtendsBox = new TextBox();
            AddFieldRow("Extends", false, ExtendsBox);

            // As in Visual Studio's property grid: a number typed in, or (Memo) picked from the list.
            StringSizeBox = new ComboBox { DropDownStyle = ComboBoxStyle.DropDown };
            StringSizeBox.Items.Add(ExtendedDataTypes.MemoText);
            StringSizeBox.Text = ExtendedDataTypes.StringSizeText(ExtendedDataTypes.DefaultStringSize);
            AddFieldRow(StringSizeCaption, true, StringSizeBox);

            EnumTypeBox = new TextBox();
            AddFieldRow(EnumTypeCaption, true, EnumTypeBox);

            // An empty last row that takes the height left over. Without one, a page of field rows only (no grid
            // to stretch) has that height shared among its rows, and the levelling of the rows (EqualiseFieldRows)
            // then pads every field to the tallest: the rows end up far apart, and the page taller than the window.
            AddRow(new Panel { Size = System.Drawing.Size.Empty, Margin = Padding.Empty }, SizeType.Percent, 100f);

            stringSizeField = new InheritedField(StringSizeBox);
            enumTypeField = new InheritedField(EnumTypeBox);

            TypeBox.SelectedIndexChanged += (s, e) =>
            {
                ApplyKind();
                OnKindChanged(EventArgs.Empty);
            };
            ExtendsBox.TextChanged += (s, e) => OnExtendsChanged(EventArgs.Empty);
            ApplyKind();
        }

        /// <summary>The Type input.</summary>
        public ComboBox TypeBox { get; private set; }

        /// <summary>The Extends input. Exposed so a lookup can be attached to it.</summary>
        public TextBox ExtendsBox { get; private set; }

        /// <summary>The String size input, shown for a String EDT only.</summary>
        public ComboBox StringSizeBox { get; private set; }

        /// <summary>The Enum type input, shown for an Enum EDT only. Exposed so a lookup can be attached to it.</summary>
        public TextBox EnumTypeBox { get; private set; }

        /// <summary>The kind of EDT. String to begin with.</summary>
        [Browsable(false)]
        public EdtKind Kind
        {
            get
            {
                var item = TypeBox.SelectedItem as KindItem;
                return item == null ? EdtKind.String : item.Kind;
            }
            set
            {
                foreach (KindItem item in TypeBox.Items)
                {
                    if (item.Kind == value) TypeBox.SelectedItem = item;
                }
            }
        }

        /// <summary>The EDT extended, or empty for none.</summary>
        [Browsable(false)]
        public string Extends
        {
            get { return ExtendsBox.Text.Trim(); }
            set { ExtendsBox.Text = value ?? string.Empty; }
        }

        /// <summary>
        /// The string size of a String EDT (Memo is <see cref="ExtendedDataTypes.MemoStringSize"/>). Null for the other
        /// kinds, and while the field holds something that is not a size.
        /// </summary>
        [Browsable(false)]
        public int? StringSize
        {
            get
            {
                int size;
                return Kind == EdtKind.String && ExtendedDataTypes.TryParseStringSize(StringSizeBox.Text, out size) ? size : (int?)null;
            }
        }

        /// <summary>The base enum of an Enum EDT. Empty for the other kinds, whatever the field holds.</summary>
        [Browsable(false)]
        public string EnumType
        {
            get { return Kind == EdtKind.Enum ? EnumTypeBox.Text.Trim() : string.Empty; }
        }

        /// <summary>True while String size shows the size of the EDT extended, and cannot be edited.</summary>
        [Browsable(false)]
        public bool StringSizeFromExtends
        {
            get { return stringSizeField.FromExtends; }
        }

        /// <summary>True while Enum type shows the base enum of the EDT extended, and cannot be edited.</summary>
        [Browsable(false)]
        public bool EnumTypeFromExtends
        {
            get { return enumTypeField.FromExtends; }
        }

        public event EventHandler KindChanged;
        public event EventHandler ExtendsChanged;

        private void OnKindChanged(EventArgs e) { KindChanged?.Invoke(this, e); }
        private void OnExtendsChanged(EventArgs e) { ExtendsChanged?.Invoke(this, e); }

        /// <summary>
        /// Shows the size the EDT inherits from the String EDT extended, and disables the field: an EDT that extends
        /// another takes its size. What the user had typed comes back with <see cref="ReleaseStringSize"/>.
        /// </summary>
        public void TakeStringSizeFromExtends(int size)
        {
            stringSizeField.Take(ExtendedDataTypes.StringSizeText(size));
        }

        /// <summary>Gives String size back to the user, with what they had typed before Extends filled it.</summary>
        public void ReleaseStringSize()
        {
            stringSizeField.Release();
        }

        /// <summary>
        /// Fills Enum type with the base enum of the EDT extended, and disables it: an EDT that extends an Enum EDT
        /// has the base enum of that one. What the user had typed comes back with <see cref="ReleaseEnumType"/>.
        /// </summary>
        public void TakeEnumTypeFromExtends(string enumType)
        {
            enumTypeField.Take(enumType);
        }

        /// <summary>Gives Enum type back to the user, with what they had typed before Extends filled it.</summary>
        public void ReleaseEnumType()
        {
            enumTypeField.Release();
        }

        /// <summary>
        /// The Technical Name, then the field of the kind: the String size of a String EDT (unless it comes from
        /// Extends), the Enum type of an Enum EDT.
        /// </summary>
        protected override Control ValidateFields()
        {
            Control invalid = base.ValidateFields();

            if (Kind == EdtKind.String && !StringSizeFromExtends)
            {
                int size;
                if (string.IsNullOrWhiteSpace(StringSizeBox.Text))
                {
                    MarkInvalid(StringSizeBox, StringSizeCaption + " is required for a String EDT.");
                    if (invalid == null) invalid = StringSizeBox;
                }
                else if (!ExtendedDataTypes.TryParseStringSize(StringSizeBox.Text, out size))
                {
                    MarkInvalid(StringSizeBox, StringSizeCaption + " is a whole number from 0 to " + ExtendedDataTypes.MaxStringSize +
                                               ", or " + ExtendedDataTypes.MemoText + ".");
                    if (invalid == null) invalid = StringSizeBox;
                }
            }

            if (Kind == EdtKind.Enum && string.IsNullOrWhiteSpace(EnumTypeBox.Text))
            {
                MarkInvalid(EnumTypeBox, EnumTypeCaption + " is required for an Enum EDT.");
                if (invalid == null) invalid = EnumTypeBox;
            }
            return invalid;
        }

        /// <summary>String size is a row of the String EDT only, Enum type of the Enum EDT only.</summary>
        private void ApplyKind()
        {
            SetFieldRowVisible(StringSizeBox, Kind == EdtKind.String);
            SetFieldRowVisible(EnumTypeBox, Kind == EdtKind.Enum);
        }

        /// <summary>
        /// A field Extends can take over: filled with the value of the EDT extended and disabled, then given back with
        /// what the user had typed before.
        /// </summary>
        private sealed class InheritedField
        {
            private readonly Control field;
            private string typed;

            public InheritedField(Control field)
            {
                this.field = field;
            }

            public bool FromExtends { get; private set; }

            public void Take(string value)
            {
                if (!FromExtends)
                {
                    typed = field.Text;
                    FromExtends = true;
                }
                field.Text = value ?? string.Empty;
                field.Enabled = false;
            }

            public void Release()
            {
                if (!FromExtends) return;

                FromExtends = false;
                field.Text = typed ?? string.Empty;
                field.Enabled = true;
            }
        }

        /// <summary>An entry of the Type drop-down: the kind, shown as Visual Studio names it.</summary>
        private sealed class KindItem
        {
            public KindItem(EdtKind kind)
            {
                Kind = kind;
            }

            public EdtKind Kind { get; private set; }

            public override string ToString()
            {
                return Kind.ToString();
            }
        }
    }
}
