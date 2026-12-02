param([string]$AppPath = (Join-Path $PSScriptRoot '..\dist\MacVMStudio.exe'))

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms,System.Drawing
[Windows.Forms.Application]::EnableVisualStyles()

$assembly = [Reflection.Assembly]::LoadFrom((Resolve-Path -LiteralPath $AppPath).Path)
$type = $assembly.GetType('MacVMStudio.MainForm', $true)
$static = [Reflection.BindingFlags]'NonPublic,Static'
$instance = [Reflection.BindingFlags]'NonPublic,Instance'
$parse = $type.GetMethod('ParseReimsGpus', $static)
$output = @'
 1. NVIDIA GeForce GTX 1060  [10de:1c03]  C:\Driver Store\nv-vk64.json
 2. Intel(R) Arc(TM) Graphics  [8086:7d55]
 3. Intel(R) Arc(TM) Graphics  [8086:56a0]  C:\Driver Store\igvk64.json
 4. Intel(R) UHD Graphics 630  [8086:3e92]  C:\Driver Store\igvk64.json
'@
$adapters = $parse.Invoke($null, @($output))
if ($adapters.Count -ne 4 -or $adapters[0].Driver -ne 'nv-vk64.json' -or $adapters[1].Driver -ne '' -or $adapters[2].PciId -ne '8086:56a0') {
    throw 'GPU list dropped an adapter or parsed its PCI ID or driver incorrectly.'
}
if ($parse.Invoke($null, @('No Vulkan GPU found')).Count -ne 0) { throw 'Empty GPU list was misread.' }

$form = $assembly.CreateInstance($type.FullName)
try {
    $gpu = $type.GetField('_cbGpu', $instance).GetValue($form)
    $config = $type.GetField('_cfg', $instance).GetValue($form)
    $choices = $type.GetMethod('UpdateGpuChoices', $instance)
    $argument = $type.GetMethod('GpuArgument', $instance)
    $sync = $type.GetMethod('SyncControlsToConfig', $instance)
    $dedicated = $type.GetMethod('NeedsDedicatedImages', $static)
    $supportsEnv = $type.GetMethod('SupportsVmEnvironment', $static)
    if (!$supportsEnv.Invoke($null, @("Options:`n      --env <KEY=VALUE>")) -or
        $supportsEnv.Invoke($null, @("Options:`n      --environment <NAME>`nNotes: --env is unavailable"))) {
        throw 'Legacy and current Reims command options were not distinguished.'
    }
    $radeons = @'
 1. AMD Radeon RX 6700S  [1002:73ef]
 2. AMD Radeon(TM) Graphics  [1002:1681]
'@
    $radeonAdapters = $parse.Invoke($null, @($radeons))
    $choices.Invoke($form, [object[]]@(,$radeonAdapters))
    if (!$dedicated.Invoke($null, @($null, $radeonAdapters))) { throw 'Automatic selection failed to enable the allocation fix on the tested Radeon-only host.' }
    foreach ($index in 1, 2) {
        $gpu.SelectedIndex = $index
        if (!$dedicated.Invoke($null, @($gpu.SelectedItem, $radeonAdapters))) { throw 'The allocation fix was not enabled for a tested Radeon.' }
    }
    $mixedAdapters = $parse.Invoke($null, @($output + "`n" + $radeons.Replace(' 1.', ' 5.').Replace(' 2.', ' 6.')))
    $gpu.SelectedIndex = 0
    $choices.Invoke($form, [object[]]@(,$mixedAdapters))
    if ($dedicated.Invoke($null, @($null, $mixedAdapters))) { throw 'Automatic selection enabled the allocation fix on a mixed host.' }
    $gpu.SelectedIndex = 1
    if ($dedicated.Invoke($null, @($gpu.SelectedItem, $mixedAdapters))) { throw 'The allocation fix was enabled for an NVIDIA GPU.' }
    $gpu.SelectedIndex = 0
    $choices.Invoke($form, [object[]]@(,$adapters))
    $gpu.SelectedIndex = 3
    $sync.Invoke($form, @())
    if ($argument.Invoke($form, @()) -ne '3' -or $config.GpuAdapterKey -ne '8086:56a0|igvk64.json') {
        throw 'Same-name Intel adapters did not retain independent selections.'
    }
    $reordered = $parse.Invoke($null, @($output.Replace(' 3.', ' 5.').Replace(' 2.', ' 3.').Replace(' 5.', ' 2.')))
    $choices.Invoke($form, [object[]]@(,$reordered))
    if ($argument.Invoke($form, @()) -ne '2' -or $gpu.SelectedItem.Key -ne '8086:56a0|igvk64.json') {
        throw 'Changing Reims list indices changed the selected device.'
    }
    $resolve = $type.GetMethod('ResolveGpuChoice', $static)
    $updated = $parse.Invoke($null, @($output.Replace('igvk64.json', 'igvk-new.json')))
    $migrated = $resolve.Invoke($null, @($updated, 'Intel(R) Arc(TM) Graphics', '8086:56a0|igvk64.json'))
    if ($migrated.PciId -ne '8086:56a0' -or $migrated.Driver -ne 'igvk-new.json') {
        throw 'A driver manifest rename lost the selected GPU.'
    }
    $ambiguous = $parse.Invoke($null, @($output + "`n 5. Intel(R) Arc(TM) Graphics  [8086:56a0]  other.json"))
    if ($null -ne $resolve.Invoke($null, @($ambiguous, 'Intel(R) Arc(TM) Graphics', '8086:56a0|old.json'))) {
        throw 'An ambiguous PCI ID silently selected an adapter.'
    }
    $font = [Drawing.Font]::new($gpu.Font.FontFamily, 18)
    try {
        $gpu.Font = $font
        $required = [Windows.Forms.TextRenderer]::MeasureText('Agj', $font).Height
        if ($gpu.ItemHeight -lt $required) { throw 'Dropdown row clips text at larger font sizes.' }
    }
    finally { $font.Dispose() }
}
finally { $form.Dispose() }

'GPU list parsing, adapter persistence, and dropdown text sizing passed.'

$capture = $type.GetMethod('CaptureOption', $static)
$captureHelp = "Options:`n      --capture [<CAPTURE>]"
if ($capture.Invoke($null, @($captureHelp, $false)) -ne ' --capture false' -or
    $capture.Invoke($null, @($captureHelp, $true)) -ne ' --capture true' -or
    $capture.Invoke($null, @('      --capture-mode <MODE>', $false)) -ne '') {
    throw 'The Reims capture option was not forwarded correctly or was sent to an older engine.'
}
$resolution = $type.GetMethod('TryReadResolution', $static)
foreach ($entry in @('3440x1440', '1440x2560', '7680x4320')) {
    $arguments = [object[]]@($entry, $null)
    if (!$resolution.Invoke($null, $arguments) -or $arguments[1] -ne $entry) {
        throw "Valid display size was rejected: $entry"
    }
}
foreach ($entry in @('65536x1080', '1600x65536', '0x1080')) {
    if ($resolution.Invoke($null, [object[]]@($entry, $null))) {
        throw "Out-of-range display size was accepted: $entry"
    }
}
'Keyboard capture argument and display size limits passed.'
