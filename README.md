# D365 F&O Visual Studio add-ins

Eight add-ins for the **Dynamics 365 Finance & Operations** developer tools in Visual Studio. They create the elements
that always go together (a form with its menu item, privileges and labels, a batch job with its classes, an SSRS report
with its data provider), write the X++ that is always the same, and fill a form design with the controls its pattern asks
for.

One wizard, one click on Generate, and the elements are in your project.

| Add-in | What it creates |
|---|---|
| [Create Form](#create-form) | A form, its table if you want one, display menu item, privileges, labels; or a parameters table with its form |
| [Create Batch Job](#create-batch-job) | Contract, service and controller classes, action menu item, privilege, labels |
| [Create EDT](#create-edt) | An extended data type with its label, and a field typed with it in the table you started from |
| [Create SSRS](#create-ssrs) | Contract, data provider and controller classes, temporary table, report, output menu item, privilege, labels |
| [Create or Edit Enum](#create-or-edit-enum) | A base enum with its values and their labels, or an extension that adds values to one |
| [Create or Extend Methods](#create-or-extend-methods) | Chain of Command methods in an extension class, overrides, `find`, `exist`, `construct`... and parm methods, for an element or a part of a form |
| [Create Data Contracts from JSON](#create-data-contracts-from-json) | A data contract class for each object of a JSON message |
| [Auto Fill Pattern Design](#auto-fill-pattern-design) | The controls of a form pattern, on a whole design or on one container |

![The Create Form wizard: names, project, label file and the label in each language](screenshots/create-form-names.png)

---

## Table of contents

- [Requirements](#requirements)
- [Installation](#installation)
  - [With the extension (recommended)](#with-the-extension-recommended)
  - [With the DLL only](#with-the-dll-only)
  - [Update or uninstall](#update-or-uninstall)
- [Starting an add-in](#starting-an-add-in)
- [The add-ins](#the-add-ins)
  - [Create Form](#create-form)
  - [Create Batch Job](#create-batch-job)
  - [Create EDT](#create-edt)
  - [Create SSRS](#create-ssrs)
  - [Create or Edit Enum](#create-or-edit-enum)
  - [Create or Extend Methods](#create-or-extend-methods)
  - [Create Data Contracts from JSON](#create-data-contracts-from-json)
  - [Auto Fill Pattern Design](#auto-fill-pattern-design)
- [Build from source](#build-from-source)
- [Troubleshooting](#troubleshooting)
- [License](#license)

---

## Requirements

- Visual Studio 2022 or 2026.
- The Finance and Operations developer tools installed in it (the *Dynamics 365* menu is there).
- An open solution with a Finance and Operations project, in a model that can be customized.

## Installation

Download the files from the [Releases](https://github.com/SogenOvitch/SOG_D365FOVSAddins/releases) page. Choose one of
the two ways below, not both.

### With the extension (recommended)

1. Close Visual Studio.
2. Double-click `D365Addins.Vsix.vsix` and pick your Visual Studio versions.
3. Start Visual Studio and wait a few seconds before opening the Dynamics 365 menu for the first time.

The extension also adds the add-ins to the right-click menu of Solution Explorer, and Create or Extend Methods to that of
the X++ editor. Details are in its [own page](src/VSIX/README.md).

### With the DLL only

Everything is in one file, `D365Addins.dll`.

1. Close Visual Studio.
2. If Windows blocks the downloaded file, unblock it: right-click > Properties > Unblock.
3. Copy it into the add-in folder of the developer tools. The `DynamicsVSTools` environment variable gives the place:

   ```powershell
   Copy-Item D365Addins.dll "$env:DynamicsVSTools\AddinExtensions"
   ```

**In a folder of your own instead:** add the folder to `Documents\Visual Studio Dynamics 365\DynamicsDevConfig.xml`,
with Visual Studio closed:

```xml
<AddInPaths xmlns:d2p1="http://schemas.microsoft.com/2003/10/Serialization/Arrays">
    <d2p1:string>C:\MyAddins</d2p1:string>
</AddInPaths>
```

### Update or uninstall

- **Extension:** install the new `.vsix` over the old one. Remove it from Extensions > Manage Extensions.
- **DLL:** replace or delete the file, with Visual Studio closed.
- **Coming from the separate DLLs** (`SOG_CreateForm.dll`, `SOG_CreateBatchJob.dll`, `SOG_AutoFillPatternDesign.dll`,
  `SOG_SharedUtils.dll`): delete them, otherwise the old add-ins stay in the menus beside the new ones.

## Starting an add-in

| From | Which add-ins | What the add-in knows |
|---|---|---|
| **Dynamics 365 > Addins** | All but Auto Fill Pattern Design | Your open projects |
| **Right-click in a designer** > Addins | All, depending on the node | The element and the node you clicked |
| **Right-click in Solution Explorer** > SOG Add-ins (extension only) | All but Auto Fill Pattern Design | The project you clicked, selected for you |
| **Right-click in the X++ editor** (extension only) | Create or Extend Methods | The element, the part of the form and the method the cursor is in |

**Started from a designer node, a wizard can also put the new element to use there.** An extra box says where, already
ticked:

| Node | Wizard | Extra step |
|---|---|---|
| A form control, in a form or a form extension | Create Form, Create Batch Job, Create SSRS | *Add button ?* adds a menu function button for the new menu item, under the name you gave it |
| A menu, a menu extension or one of their elements | Create Form, Create Batch Job, Create SSRS | *Add to menu ?* adds the new menu item to the menu |
| A table, a table extension or their fields | Create EDT | *Add field ?* adds a field typed with the new EDT |

When the project you choose cannot change that element, the box is greyed out and the reason is written under it.

![Create Form started on a button group: the wizard offers to add a button there](screenshots/add-button.png)

## The add-ins

The wizards share these pages.

- **Before you begin.** What the wizard needs, what it creates, and what is left to you. *Don't show this page again*
  skips it from the next time on; **Back** still leads to it.
- **Name, project and label.** A technical name, the project (the one you right-clicked, or the startup project), the
  label file, and the label text in each language of that file (en-US is required). In Create SSRS, the label ID and its
  texts are on the *Controller* page.
- **Review and generate.** The list of what will be created. Nothing is written before you click **Generate**; each line
  then shows its status and message, and the log can be exported.

**Label ID** follows the technical name until you change it, and the wizard creates that label. To use one that exists, pick
it in the lookup or type its ID: its texts are shown and it is reused. A label of another file is given by its full
reference, such as `@SYS7149`.

**The label of a privilege** has its own ID, beside the name of the privilege: the label of the element with the same suffix,
such as `MyReportView`, until you change it. Its texts are proposed from those of the main label, such as *My report (read)*.
Type over one to change it; clear it to get the proposed text back.

**Names are checked on their page.** A name that X++ does not accept, or that another model already uses, is refused.

**What exists already in the model of your project** is marked *Already exists* on the last page. It is left as it is,
unless you tick *Overwrite*: everything changed in it is then lost. Labels are never overwritten, nor are the button, menu
element or field that a wizard adds to an existing element.

**When something fails,** the wizard stops there. Correct the cause and click **Generate** again, or go **Back**: what you
entered is kept.

### Create Form

Creates:

- the form, with its caption
- a table, if you tick *Create table*, as the data source of the form
- the display menu item
- the *View* and *Maintain* privileges on it
- the labels of the form and of the privileges

The *Menu item and security* page suggests the names of the menu item and of the privileges, and the labels of the privileges.

![What Create Form is about to generate](screenshots/create-form-components.png)

Follow it with [Auto Fill Pattern Design](#auto-fill-pattern-design) on the new form to get its controls.

**Parameters form.** Tick it for the settings of a module. The wizard then creates a table like `CustParameters`, with one
record per company and its `find()`, which creates the record the first time, and a form that calls it when it opens. You
choose the tabs to start with:

- *General tab*: an empty tab for the fields you will add to the table.
- *Number sequences tab*: the list where users choose the number sequence of each data type of your module. It needs a
  value of the enum `NumberSeqModule`, and stays empty until your model has a class that extends
  `NumberSeqApplicationModule` for that module.
- Neither: the design is empty, for you to choose a pattern.

![The tabs of a parameters form and the module of its number sequences](screenshots/create-form-parameters.png)

### Create Batch Job

Creates a job on the SysOperation framework:

- the contract class, with samples
- the service class, with samples in its `process` method
- the controller class, ready to run
- the action menu item that starts the controller
- the *Maintain* privilege on it
- the labels of the job and of the privilege

A page for each class suggests its name from the name of the job. The *Controller* page also names the menu item and the
privilege, and proposes the label of the privilege.

![The data contract page, with the suggested class name](screenshots/create-batch-contract.png)

![What Create Batch Job is about to generate](screenshots/create-batch-components.png)

### Create EDT

Creates an extended data type of any kind: String, Integer, Int64, Real, Enum, Date, Time, UtcDateTime, Guid or Container.

- **Extends** has a lookup that lists the EDTs of the chosen type. The string size, or the base enum, then comes from
  the EDT you extend and is greyed out.
- **Enum type** has a lookup on the base enums.
- Both are checked against the metadata before you can go on.

![The Create EDT wizard: a string that extends Num and takes its size](screenshots/create-edt-type.png)

### Create SSRS

Creates a report from its parameters and its data, without leaving the wizard:

- the data contract class, one member for each parameter; *Visible* decides whether the report shows it
- the temporary table, if you tick *Create table*
- the data provider class, one dataset for each table you list
- the report, with its datasets and parameters and a first precision design holding a title
- the controller class
- the output menu item and the *View* privilege on it
- the labels

The *Type* and *Table* columns have lookups: data types for the contract, tables for the data provider. The *Controller*
page also names the menu item and the privilege, and chooses the label of each.

**A label for each parameter** (optional, with a lookup): *Label ID* takes a label that exists, such as `@SYS7149`, and shows
its en-US text. A type that has a label proposes it, in grey: the report dialog shows that one without any code. Choose
another, and the parameter gets it in the data contract class.

**Query** (optional, with a lookup) lets users filter the data in the report dialog: the data provider class gets the
query and a `processReport()` that runs it, and the datasets of the report get their dynamic filter.

![The data contract page: the parameters of the report and their labels](screenshots/create-ssrs-contract.png)

![The data provider page: the query, the table to create and the datasets](screenshots/create-ssrs-provider.png)

![The controller page: the menu item, the privilege, and the labels of both with their texts](screenshots/create-ssrs-controller.png)

![What Create SSRS is about to generate](screenshots/create-ssrs-components.png)

### Create or Edit Enum

Enter a name, or right-click an enum or one of its values. What happens depends on where the enum is:

| The enum | The wizard |
|---|---|
| does not exist | creates it in the model of your project |
| is in the model of your project | changes its label and its values |
| is in another model and is extensible | adds your values to an enum extension in your model, created if there is none; the values that exist are shown in grey |
| is in another model and is not extensible | refuses it, and says why |

Each value has its label, with a text per language. The ID of a new label is `<enum>_<value>` until you change it; a label
that exists can be used instead, with the lookup. An enum that is not extensible also has a *Value* column for the numbers.

![The values of an enum, with their labels in each language](screenshots/create-enum-values.png)

### Create or Extend Methods

Extends methods with Chain of Command, and adds new ones. Start it on a class, a table, a view, a map, a data entity or a
form, on a data source, a field of a data source or a control of a form, or on any of their methods: in a designer, or in the
X++ editor with a right-click in the code.

**Element.** Choose the type, then the element: its lookup lists the elements of that type. For a part of a form, a second
lookup lists its data sources, fields or controls. *Write to* tells where the methods go:

- **The element itself,** when it is in the model of your project: a class, a table, a view, a map, a data entity, a form, or a
  data source, a field or a control of that form. You can choose an extension class instead.
- **An extension class,** always for an element of another model. The one proposed is that of your model which extends the
  same element, if there is one. Otherwise it is a new one, such as `CustTable_Table_MyModel_Extension`, or
  `CustTable_Name_FC_MyModel_Extension` for a control. Check it, or enter another name.

![The element, and the extension class the methods go into](screenshots/methods-element.png)

**Existing methods.** All those the element has code for, those it inherits, and those of the system, whether it overrides
them or not: `insert` on a table, `active` on a data source, `modified` on a control... Tick the ones you want. The wizard
writes each with its signature and its call to `next`, or to `super` in the element itself. A method that cannot be wrapped is
in grey, with the reason: a private method, a constructor, a final method without `Wrappable(true)`, `Hookable(false)`, a
method of a control that overrides nothing... The method you started on is ticked already.

![The methods of a table, its own and those of the system](screenshots/methods-existing.png)

**New methods.** On a table, `find`, `exist` and `findRecId`; *Key* chooses the unique index whose fields are the parameters.
On a class, `construct` and `main` (`main` only in the class itself).

![The method templates of a table, and its key](screenshots/methods-new.png)

**Parm methods.** On a class or a form, or in the extension class of a part of a form: a variable and its parm method for each property you enter, with its
name and its type. In a data contract, the methods get `DataMember`.

![Parm methods: one per property](screenshots/methods-parm.png)

**Code** shows what will be written. Go through the pages without choosing any method to create the extension class alone.

![The code that will be written](screenshots/methods-code.png)

### Create Data Contracts from JSON

Paste an example of the JSON, or choose *JSON schema* and paste the schema. Each object becomes a data contract class with a
parm method per key, and objects of the same shape share a class. The next page names the classes and lists what the JSON does
not tell, such as the type of a value that is empty.

![The JSON message](screenshots/create-json-message.png)

![The classes it gives](screenshots/create-json-contracts.png)

### Auto Fill Pattern Design

Right-click a form in its designer, on:

- the **Design** node, to fill the whole form with a form pattern
- a **container control**, such as a group or a tab page, to fill it with a subpattern
- in a **form extension**, a container the extension adds

Pick a pattern among those that apply there, and the add-in creates the controls it requires, down to the subpatterns.

![The pattern dialog on a form design](screenshots/autofill-design.png)

- **Add optional controls ?** also creates the controls the pattern does not require.
- **When a container takes one subpattern**, it is applied. When it takes several, the add-in asks which one; you can
  skip it and choose later.
- **In a form extension**, the names of the new controls get a prefix, which you can change or empty.

![The pattern dialog on a container of a form extension, with the prefix of the control names](screenshots/autofill-extension.png)

> **What was under the node is replaced.** Unsaved changes are saved first and the designer is reloaded, so there is no
> undo. Commit your work before.

## Build from source

You need Visual Studio 2022 or 2026 with the Finance and Operations developer tools and the *Visual Studio extension
development* workload. Open `D365Addins.sln`, or build from a developer command prompt:

```
msbuild D365Addins.sln -restore -p:Configuration=Release
```

| Project | Role | Output |
|---|---|---|
| `src\D365Addins` | The add-ins | `D365Addins.dll` |
| `src\VSIX` | The extension that installs them ([more](src/VSIX/README.md)) | `D365Addins.Vsix.vsix` |
| `src\D365Addins.SharedUtils` | The code they share, usable from other add-ins and tools | `D365Addins.SharedUtils.dll` |

- **Building inside Visual Studio also installs the add-ins there:** the DLL is copied to `AddinExtensions`. A build from
  the command line installs nothing.
- **Your own name in the menus:** `Branding.props` holds every name shown to the user. Change it there, or for one build:
  `-p:BrandName=Contoso -p:BrandCompany=Contoso`.
- **One DLL, packages included:** the wizards use [WizardKit](https://www.nuget.org/packages/WizardKit) and the
  D365KnowledgeBase packages from nuget.org. `build\MergePackages.targets` merges them into `D365Addins.dll` right after
  it compiles.
- **The developer tools are not found:** name their folder in a `Directory.Build.user.props` file, beside the solution
  and ignored by git. `Directory.Build.props` shows the values it can hold.

## Troubleshooting

| Problem | What to do |
|---|---|
| The add-ins are not in the menus | Restart Visual Studio once: the developer tools read the add-in folders only when their menu first opens. With the DLL alone, check that it is not blocked by Windows. |
| Each add-in is listed twice | Two copies are installed. Keep the extension or the DLL, and delete the older `SOG_*.dll` files. |
| *Projects not found or customization not allowed* | Open a solution with a Finance and Operations project whose model can be customized. |
| The extension does not seem to do anything | View > Output, then the *SOG Add-ins* pane, says what it loaded and any error. |

## License

[MIT](LICENSE)
