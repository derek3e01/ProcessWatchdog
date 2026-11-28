#Requires -Version 7.5
<#
.SYNOPSIS
Configures or removes a single-assembly build for an SDK-style C# project.
.DESCRIPTION
Merges the project's managed copy-local dependencies into its own output assembly.
The output name and type are determined by MSBuild. Release is enabled by default;
use -AllConfigurations for every current and future configuration, or specify
-Configurations. Run -Remove to reverse changes made by this script.
.PARAMETER ProjectPath
Path to a .csproj, or to a directory containing exactly one .csproj. Defaults to the current directory.
.PARAMETER Configurations
Build configurations to merge. Defaults to Release.
.PARAMETER AllConfigurations
Enable merging in every build configuration, including configurations added later.
.PARAMETER Remove
Remove only the configuration installed by this script.
.EXAMPLE
pwsh -File C:\tools\Set-SingleAssemblyBuild.ps1
.EXAMPLE
pwsh -File C:\tools\Set-SingleAssemblyBuild.ps1 -AllConfigurations
.EXAMPLE
& C:\tools\Set-SingleAssemblyBuild.ps1 -Configurations Debug,Release
.EXAMPLE
pwsh -File C:\tools\Set-SingleAssemblyBuild.ps1 -Remove
#>
[CmdletBinding(SupportsShouldProcess, DefaultParameterSetName = 'Selected')]
param(
	[string] $ProjectPath = (Get-Location).Path,
	[Parameter(ParameterSetName = 'Selected')]
	[ValidateNotNullOrEmpty()]
	[string[]] $Configurations = @('Release'),
	[Parameter(Mandatory, ParameterSetName = 'All')]
	[switch] $AllConfigurations,
	[Parameter(Mandatory, ParameterSetName = 'Remove')]
	[switch] $Remove
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Read-ProjectFile {
	param([string] $Path)
	$reader = [System.IO.StreamReader]::new($Path, [System.Text.UTF8Encoding]::new($false, $true), $true)
	try {
		$text = $reader.ReadToEnd()
		return @{ Text = $text; Encoding = $reader.CurrentEncoding }
	}
	finally { $reader.Dispose() }
}

$path = (Resolve-Path -LiteralPath $ProjectPath).Path
if (Test-Path -LiteralPath $path -PathType Container) {
	$projects = @(Get-ChildItem -LiteralPath $path -Filter '*.csproj' -File)
	if ($projects.Count -ne 1) { throw "Expected exactly one .csproj in '$path'; specify -ProjectPath explicitly." }
	$path = $projects[0].FullName
}
if (-not (Test-Path -LiteralPath $path -PathType Leaf) -or [IO.Path]::GetExtension($path) -ine '.csproj') {
	throw "Not a C# project file: $path"
}
$project = Read-ProjectFile $path
$text = $project.Text
try { $xml = [xml] $text } catch { throw "Cannot parse project '$path': $_" }
if ($xml.DocumentElement.LocalName -ne 'Project' -or -not $xml.DocumentElement.HasAttribute('Sdk')) {
	throw 'Only SDK-style C# projects with a Project Sdk attribute are supported.'
}
$directory = [IO.Path]::GetDirectoryName($path)
$name = [IO.Path]::GetFileNameWithoutExtension($path)
$targetName = "$name.SingleAssembly.targets"
$targetPath = Join-Path $directory $targetName
$statePath = Join-Path $directory "$name.SingleAssembly.state.json"
$begin = '<!-- SingleAssemblyBuild: begin -->'
$end = '<!-- SingleAssemblyBuild: end -->'
$blockPattern = '(?s)[ \t]*' + [regex]::Escape($begin) + '.*?' + [regex]::Escape($end) + '\r?\n'
$blockMatches = [regex]::Matches($text, $blockPattern)
$state = $null
if (Test-Path -LiteralPath $statePath) {
	$state = Get-Content -LiteralPath $statePath -Raw | ConvertFrom-Json
	if ($blockMatches.Count -ne 1 -or -not (Test-Path -LiteralPath $targetPath -PathType Leaf)) {
		throw 'Single-assembly state is incomplete. Restore the missing files or remove the configuration manually.'
	}
	$blockHash = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($blockMatches[0].Value)))
	if ($blockHash -ne $state.BlockHash -or (Get-FileHash -LiteralPath $targetPath -Algorithm SHA256).Hash -ne $state.TargetHash) {
		throw 'The installed project block or targets file was modified. Resolve the changes manually before continuing.'
	}
} elseif ($blockMatches.Count -ne 0 -or (Test-Path -LiteralPath $targetPath)) {
	throw 'Existing single-assembly files or markers do not belong to this script; refusing to overwrite them.'
}

if ($Remove) {
	if ($null -eq $state) { throw 'This project has no single-assembly configuration installed by this script.' }
	if ($PSCmdlet.ShouldProcess($path, 'Remove single-assembly build configuration')) {
		$newText = $text.Remove($blockMatches[0].Index, $blockMatches[0].Length)
		[IO.File]::WriteAllText($path, $newText, $project.Encoding)
		Remove-Item -LiteralPath $targetPath, $statePath -Confirm:$false
		Write-Output "Removed single-assembly build configuration from $path. Rebuild using the previous configuration."
	}
	return
}

$existingPackage = $false
if ($null -eq $state) {
	if ($text -match '(?i)<ILRepackTargetsFile\b|<Import\b[^>]*ILRepack' -or (Test-Path -LiteralPath (Join-Path $directory 'ILRepack.Config.props'))) {
		throw 'Custom ILRepack imports or ILRepack.Config.props require manual integration.'
	}
	$packages = @($xml.SelectNodes("//*[local-name()='PackageReference']") | Where-Object { $_.GetAttribute('Include') -ieq 'ILRepack.Lib.MSBuild.Task' })
	if ($packages.Count -gt 1 -or ($packages.Count -eq 1 -and ($packages[0].HasAttribute('Condition') -or $packages[0].ParentNode.HasAttribute('Condition')))) {
		throw 'Conditional or multiple ILRepack package references require manual integration.'
	}
	$existingPackage = $packages.Count -eq 1
}

$propertyOutput = & dotnet msbuild $path -nologo -getProperty:Configurations,ManagePackageVersionsCentrally 2>&1
if ($LASTEXITCODE -ne 0) { throw "Could not evaluate project configurations: $($propertyOutput -join [Environment]::NewLine)" }
$properties = ($propertyOutput -join [Environment]::NewLine) | ConvertFrom-Json
if ($properties.Properties.ManagePackageVersionsCentrally -eq 'true') {
	throw 'Central Package Management is enabled. This script does not change shared package-version files.'
}
$known = @($properties.Properties.Configurations -split ';' | Where-Object { $_ })
if (-not $AllConfigurations) {
	foreach ($configuration in $Configurations) {
		if ($configuration -notin $known) { throw "Unknown configuration '$configuration'. Available: $($known -join ', ')." }
	}
}
Write-Output "Detected configurations: $($known -join ', ')"
$condition = if ($AllConfigurations) { "'`$(IsCrossTargetingBuild)' != 'true'" } else {
	$parts = @($Configurations | Select-Object -Unique | ForEach-Object {
		$escaped = [Security.SecurityElement]::Escape($_)
		"'`$(Configuration)' == '$escaped'"
	})
	"'`$(IsCrossTargetingBuild)' != 'true' and ($($parts -join ' or '))"
}
if ($Configurations | Where-Object { $_ -match "['`\r`\n]" }) { throw 'Configuration names containing quotes or newlines are not supported.' }

$targetTemplate = @'
<Project>
  <PropertyGroup Condition="__CONDITION__">
	<CopyLocalLockFileAssemblies>true</CopyLocalLockFileAssemblies>
  </PropertyGroup>
  <Target Name="SingleAssemblyRepack" AfterTargets="Build" Condition="__CONDITION__">
	<Error Condition="'$(SignAssembly)' == 'true'" Text="SingleAssemblyRepack does not support signed projects. Configure ILRepack signing explicitly." />
	<ItemGroup>
	  <_SingleAssemblyDependencies Include="@(ReferenceCopyLocalPaths)" Condition="'%(ReferenceCopyLocalPaths.Extension)' == '.dll' and '%(ReferenceCopyLocalPaths.DestinationSubDirectory)' == ''" />
	  <_SingleAssemblyInputs Include="@(IntermediateAssembly)" />
	  <_SingleAssemblyInputs Include="@(_SingleAssemblyDependencies)" />
	</ItemGroup>
	<MakeDir Directories="$(IntermediateOutputPath)single-assembly" />
	<Delete Files="$(IntermediateOutputPath)single-assembly\$(TargetName).pdb" />
	<ILRepack InputAssemblies="@(_SingleAssemblyInputs)"
			  OutputFile="$(IntermediateOutputPath)single-assembly\$(TargetFileName)"
			  TargetKind="SameAsPrimaryAssembly" DebugInfo="true" Internalize="true" />
	<Copy SourceFiles="$(IntermediateOutputPath)single-assembly\$(TargetFileName)" DestinationFiles="$(TargetPath)" />
	<Copy SourceFiles="$(IntermediateOutputPath)single-assembly\$(TargetName).pdb" DestinationFiles="$(TargetDir)$(TargetName).pdb" Condition="Exists('$(IntermediateOutputPath)single-assembly\$(TargetName).pdb')" />
	<Delete Files="$(TargetDir)$(TargetName).pdb" Condition="!Exists('$(IntermediateOutputPath)single-assembly\$(TargetName).pdb')" />
	<Delete Files="@(_SingleAssemblyDependencies->'$(TargetDir)%(Filename)%(Extension)')" />
  </Target>
</Project>
'@
$targetContent = $targetTemplate.Replace('__CONDITION__', $condition)
$newline = if ($text.Contains("`r`n")) { "`r`n" } else { "`n" }
$escapedTarget = [Security.SecurityElement]::Escape($targetName)
$packageBlock = if ($existingPackage) { '' } else {
	@'
  <ItemGroup>
	<PackageReference Include="ILRepack.Lib.MSBuild.Task" Version="2.0.48" PrivateAssets="all" />
  </ItemGroup>
'@ + "`n"
}
$block = @'
  <!-- SingleAssemblyBuild: begin -->
  <PropertyGroup>
	<ILRepackTargetsFile>$(MSBuildProjectDirectory)\__TARGET__</ILRepackTargetsFile>
  </PropertyGroup>
__PACKAGE__  <!-- SingleAssemblyBuild: end -->
'@.Replace('__TARGET__', $escapedTarget).Replace('__PACKAGE__', $packageBlock).Replace("`r`n", "`n").Replace("`n", $newline) + $newline
if ($null -ne $state) {
	$block = $blockMatches[0].Value
	$newText = $text
} else {
	$closing = [regex]::Matches($text, '(?m)^[ \t]*</Project\s*>')
	if ($closing.Count -ne 1) { throw 'Expected a standalone </Project> closing tag.' }
	$newText = $text.Insert($closing[0].Index, $block)
}
$utf8 = [Text.UTF8Encoding]::new($false)
$targetHash = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($utf8.GetBytes($targetContent)))
$blockHash = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($block)))
$newState = @{ BlockHash = $blockHash; TargetHash = $targetHash } | ConvertTo-Json
if ($PSCmdlet.ShouldProcess($path, 'Configure single-assembly build')) {
	[IO.File]::WriteAllText($targetPath, $targetContent, $utf8)
	[IO.File]::WriteAllText($statePath, $newState, $utf8)
	[IO.File]::WriteAllText($path, $newText, $project.Encoding)
	Write-Output "Configured $path. Build the project to restore the ILRepack package and produce the merged output."
}
