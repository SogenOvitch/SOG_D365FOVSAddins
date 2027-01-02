# VSIX

A Visual Studio extension (VSIX) that:

1. **Installs the add-ins on any machine.** `D365Addins.dll` travels in the `Addins` folder of the extension.
   At start-up the package adds that folder to the Finance and Operations add-in paths, so the add-ins appear in
   Dynamics 365 > Addins and in the designers' right-click menu without copying anything into the Finance and
   Operations extension. On a development machine whose tools run in compatibility mode (the usual case) the paths are the
   `<AddInPaths>` of `Documents\Visual Studio Dynamics 365\DynamicsDevConfig.xml`. The tools keep that file in memory
   and save it at every start, so the package does not edit it directly. It adds the folder to the tools' own
   configuration once they have loaded it, and the tools write the file (`ConfigurationAddinPaths` in
   `D365Addins`). The add-ins are then available in the same session. Outside compatibility mode the paths are a
   Visual Studio setting.
   That file belongs to the user and is shared by every Visual Studio (2022, 2026, the experimental instance), so
   the package adds its folder only when no folder already listed there holds `D365Addins.dll`. Such a folder can
   be one added by hand, or by this extension in another Visual Studio. Each add-in is then listed once.
2. **Adds a submenu to Solution Explorer's right-click menu** on the project, folder and element nodes of
   Finance and Operations projects. Every main-menu add-in of `D365Addins` is listed; nothing has to be declared
   here when one is added. An add-in that implements `ISolutionExplorerAddin` chooses its caption and its place there.
3. **Adds add-ins to the right-click menu of the X++ editor.** Every class of `D365Addins` that implements
   `ICodeEditorAddin` is listed there, in the files of the elements it accepts. The menu is the one of every code editor:
   in another file, a `.cs` for instance, nothing is added.
4. **Tells the add-in what was right-clicked.** While an add-in started from that menu runs,
   `SolutionExplorerSelection.Current` (in `D365Addins`) gives the project, the folder, and for an element its
   name and metadata type. The wizards use it to pre-select the project. From the X++ editor, `MethodSelection` gives the
   element, the part of the form and the method the cursor is in.

Installs into Visual Studio 2022 and 2026 (`[17.0, 19.0)`, 64-bit).

## Names shown to the user (branding)

Every name a user sees comes from `Branding.props`, in the solution folder (Solution Items). It is the only file to
change to build the add-ins under another name.

| Value of `Branding.props` | Where it appears |
|---|---|
| `BrandProductName` | Extension name in Extensions > Manage Extensions; Help > About |
| `BrandMenuCaption` | The Solution Explorer submenu; the Output window pane; the title of the extension's message boxes |
| `BrandCompany` | Publisher of the extension; company of the assemblies |
| `BrandDescription` | Description in Extensions > Manage Extensions and Help > About; description of the assembly |
| `AddinResource` items | Captions of the add-ins (menus, dialog titles) |

`build\Branding.targets` applies them at build time:

- `source.extension.vsixmanifest` and `AddinsPackage.vsct` contain `$(BrandProductName)`, `$(BrandMenuCaption)`...
  The build replaces them in the copies it packs: `obj\<Configuration>\extension.vsixmanifest` and
  `obj\<Configuration>\Branding\AddinsPackage.vsct`. A `$(Brand...)` name that `Branding.targets` does not know
  stops the build.
- Code reads them as constants of `AddinResources`, a class written to `obj\<Configuration>\AddinResources.g.cs` at each
  build (D365Addins and this project). Constants, so the attributes can use them
  (`InstalledProductRegistration`, `AssemblyInfo.cs`).

To try another name without editing the file: `msbuild ... -p:BrandName=Contoso -p:BrandCompany=Contoso`.

The extension's identity (manifest `Identity Id`, package and command GUIDs) stays the same whatever the names: it is
never shown, and two brandings are not meant to be installed side by side.

## Build

In Visual Studio: build the solution; the file is `src\VSIX\bin\<Configuration>\D365Addins.Vsix.vsix`.

From a developer command prompt, in the solution folder (does not deploy anything):

```
msbuild src\VSIX\VSIX.csproj -restore -p:Configuration=Release
```

## Try it without installing

Set `VSIX` as start-up project and press F5: Visual Studio starts its *experimental instance* with the extension
deployed there only. Open a Finance and Operations solution in it and right-click a project.

## When something goes wrong

- **View > Output, the pane named after `BrandMenuCaption`**: the package writes there when it loads, what it did with
  the add-in folder, which add-ins it found, and every error it hits (a context menu cannot show an error box on each
  right-click). No pane at all means the package did not load.
- **Activity log of the experimental instance**: F5 starts it with `/log`, so
  `%APPDATA%\Microsoft\VisualStudio\18.0_<id>Exp\ActivityLog.xml` lists every package load. Look for
  `AddinsPackage`.
- An error from the X++ editor (`TypeInfoManager`, "Development configuration is null", "Could not retrieve
  configuration service") comes from the Finance and Operations tools, not from this extension.

## Install on another machine

Close Visual Studio, double-click `D365Addins.Vsix.vsix`, pick the Visual Studio versions. The Finance and Operations
tools must already be installed. Uninstall from Extensions > Manage Extensions.

The first time Visual Studio starts after the install, wait a few seconds before opening the Dynamics 365 menu: the
Finance and Operations tools read the add-in folders once per session, and the package registers its folder in the
background at start-up. If the add-ins are missing from Dynamics 365 > Addins, restart Visual Studio once. The Solution
Explorer menu does not depend on this.

## On the development machine

The add-in project copies its DLL into the Finance and Operations extension's `AddinExtensions` folder after each
build inside Visual Studio. When the package finds it there it does not register its own folder, otherwise every add-in
would be listed twice.

## Files

| File | Role |
|---|---|
| `source.extension.vsixmanifest` | Identity, supported Visual Studio versions; names from `Branding.props`. |
| `AddinsPackage.vsct` | The submenu and where it is placed (project, folder, item context menus), and the entries of the code editor's menu. |
| `AddinsPackage.cs` | The package: registers the add-in folder, creates the menus. |
| `AddinFolder.cs` | Adds the `Addins` folder to the Finance and Operations add-in folders. |
| `SolutionExplorerMenu.cs` | Shows the submenu on Finance and Operations projects. |
| `CodeEditorMenu.cs` | Shows add-ins in the X++ editor. |
| `AddinCommands.cs` | The entries of a menu that lists add-ins: their captions, which are shown, starting one. |
| `AddinBridge.cs` | The only code that calls into `D365Addins` (add-in list, start, configuration's add-in paths). |
| `DynamicItemMenuCommand.cs` | A menu entry repeated once per add-in. |
| `OutputLog.cs` | The Output window pane. |
