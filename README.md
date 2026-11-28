# ProcessWatchdog (.NET Framework 4.8.1)

A fully async helper to **ensure** programs are running or **launch** them unconditionally.
Supports multiple process-name matches, JSON configuration, optional elevation, readiness wait, and retry policies (Polly).

## Quickstart

```powershell
# from the ProcessWatchdog directory
.\scripts\build.ps1 -Configuration Release
```

Release builds merge the library's managed dependencies into `src\ProcessWatchdog\bin\Release\net481\ProcessWatchdog.dll`. Debug builds keep the dependencies as separate files. The merged DLL still requires .NET Framework 4.8.1 on the target machine.

Edit `config\apps.json` to track your own apps.

## Configure another project

From PowerShell 7.5 or later, run `scripts\Set-SingleAssemblyBuild.ps1` from a directory containing one SDK-style C# project, or use `-ProjectPath` to select a project. The default enables merging for Release only. For example, from a project directory:

```powershell
& 'C:\path\to\Set-SingleAssemblyBuild.ps1'                     # Release
& 'C:\path\to\Set-SingleAssemblyBuild.ps1' -AllConfigurations  # All current and future configurations
& 'C:\path\to\Set-SingleAssemblyBuild.ps1' -Configurations Debug,Release
& 'C:\path\to\Set-SingleAssemblyBuild.ps1' -Remove             # Restore prior configuration
```

The script detects the project's configurations and uses its actual assembly name and output type: configuring ProcessWatchdog produces `ProcessWatchdog.dll`; configuring a consuming project merges its dependencies into that project's output instead. The script does not rename a consumer's assembly. Use `-WhatIf` to preview changes. Keep the generated `.SingleAssembly.targets` and `.SingleAssembly.state.json` files with the project so the configuration can be updated or removed. Existing unmodified ILRepack targets are restored by `-Remove`.

The merge covers managed, copy-local DLLs in the output root; framework and satellite files are not merged. Native DLLs cannot be merged and may cause the build to fail if selected as inputs. Strong-named projects, central package management, and custom ILRepack imports require manual integration. ILRepack can fail on incompatible assemblies; test the merged output in the intended environment.