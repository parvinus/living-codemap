[CmdletBinding(SupportsShouldProcess)]
param(
	[string]$ApiKey = $env:NUGET_API_KEY,
	[string]$Source = 'https://api.nuget.org/v3/index.json',
	[string]$Version = '0.1.0-alpha.1'
)

$ErrorActionPreference = 'Stop'

if ([string]::IsNullOrWhiteSpace($ApiKey) -and -not $WhatIfPreference) {
	throw 'Set NUGET_API_KEY in the current PowerShell process before publishing.'
}

$repositoryRoot = Split-Path -Parent $PSScriptRoot
Set-Location $repositoryRoot

if ((git status --porcelain)) {
	throw 'The repository must have a clean working tree before publishing.'
}

$packageIds = @(
	'LivingCodemap.Access.Contract',
	'LivingCodemap.Engine.Analysis.Contract',
	'LivingCodemap.Infrastructure.Definitions',
	'LivingCodemap.Manager.Contract',
	'LivingCodemap.Access.Service',
	'LivingCodemap.Engine.Analysis.Service',
	'LivingCodemap.Manager.Service',
	'LivingCodemap.Infrastructure.Hosting',
	'LivingCodemap.Tool'
)

$packageDirectory = Join-Path $repositoryRoot 'artifacts\packages'
if (Test-Path $packageDirectory) {
	Remove-Item $packageDirectory -Recurse -Force
}

dotnet pack LivingCodemap.slnx -c Release -o $packageDirectory -p:Version=$Version
if ($LASTEXITCODE -ne 0) {
	throw 'Package creation failed.'
}

foreach ($packageId in $packageIds) {
	$packagePath = Join-Path $packageDirectory "$packageId.$Version.nupkg"
	if (-not (Test-Path $packagePath)) {
		throw "Expected package was not created: $packagePath"
	}

	if ($PSCmdlet.ShouldProcess($packagePath, "Publish to $Source")) {
		dotnet nuget push $packagePath --api-key $ApiKey --source $Source --skip-duplicate
		if ($LASTEXITCODE -ne 0) {
			throw "Package publication failed: $packagePath"
		}
	}
}
