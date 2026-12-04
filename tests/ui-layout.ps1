param([string]$AppPath = (Join-Path $PSScriptRoot '..\dist\MacVMStudio.exe'), [string]$ScreenshotDirectory)
$ErrorActionPreference = 'Stop'
Add-Type -TypeDefinition 'using System.Runtime.InteropServices; public static class MacNestDpi { [DllImport("user32.dll")] public static extern bool SetProcessDPIAware(); [DllImport("user32.dll")] public static extern bool GetLayeredWindowAttributes(System.IntPtr hwnd, out uint color, out byte alpha, out uint flags); }'
[void][MacNestDpi]::SetProcessDPIAware()
Add-Type -AssemblyName System.Windows.Forms,System.Drawing
[Windows.Forms.Application]::EnableVisualStyles()
$assembly = [Reflection.Assembly]::LoadFrom((Resolve-Path -LiteralPath $AppPath).Path)
$type = $assembly.GetType('MacVMStudio.MainForm', $true)
$flags = [Reflection.BindingFlags]'NonPublic,Instance'
$form = $assembly.CreateInstance($type.FullName)
function Get-Field($name) { $type.GetField($name, $flags).GetValue($form) }
function Assert-Bounds($control) {
    if ($control.Left -lt 0 -or $control.Right -gt $control.Parent.ClientSize.Width -or $control.Bottom -gt $control.Parent.ClientSize.Height) {
        throw "$($control.Text) exceeds its parent: $($control.Bounds) in $($control.Parent.ClientSize)"
    }
}
function Save-Snapshot($name) {
    if (!$ScreenshotDirectory) { return }
    $bitmap = [Drawing.Bitmap]::new($form.Width, $form.Height)
    try {
        $form.DrawToBitmap($bitmap, [Drawing.Rectangle]::new(0, 0, $bitmap.Width, $bitmap.Height))
        $bitmap.Save((Join-Path $ScreenshotDirectory "$name.png"), [Drawing.Imaging.ImageFormat]::Png)
    } finally { $bitmap.Dispose() }
}
try {
    $event = [Windows.Forms.Form].GetField('EVENT_SHOWN', [Reflection.BindingFlags]'Static,NonPublic')
    $events = [ComponentModel.Component].GetProperty('Events',$flags).GetValue($form,$null)
    $key = $event.GetValue($null)
    $events.RemoveHandler($key,$events[$key])
    $form.Show()
    [Windows.Forms.Application]::DoEvents()
    $view = Get-Field '_segView'
    $body = Get-Field '_pnlBody'
    $left = Get-Field '_pnlLeft'
    $right = Get-Field '_cardRight'
    $themeButton = Get-Field '_btnTheme'
    $themeMenu = Get-Field '_themeMenu'
    $language = Get-Field '_segLang'
    $status = @((Get-Field '_pillWhpx'), (Get-Field '_pillEngine'), (Get-Field '_pillTools'))
    $brand = @((Get-Field '_headerIcon'), (Get-Field '_lblAppTitle'), (Get-Field '_lblAppSub'))
    $config = Get-Field '_cfg'
    $glassOption = Get-Field '_glassOption'
    if (![Windows.Forms.SystemInformation]::HighContrast) {
        function Assert-Glass($allowed) {
            if ($allowed) {
                [uint32]$keyColor=0; [byte]$alpha=0; [uint32]$layerFlags=0
                if (![MacNestDpi]::GetLayeredWindowAttributes($form.Handle,[ref]$keyColor,[ref]$alpha,[ref]$layerFlags) -or
                    $layerFlags -ne 2 -or $alpha -lt 198 -or $alpha -gt 200) {
                    throw 'Windows did not apply per-window alpha.'
                }
            } elseif ($form.Opacity -ne 1.0) { throw 'The opaque option did not take effect.' }
            if ($glassOption.Checked -ne $allowed -or $config.WindowGlass -ne $allowed) {
                throw 'The transparency preference is out of sync.'
            }
        }
        Assert-Glass $true
        $glassOption.PerformClick()
        Assert-Glass $false
        $glassOption.PerformClick()
        Assert-Glass $true
    }
    $layoutScale = $view.Height / 30.0
    $graphics = $form.CreateGraphics()
    try { "DPI $($graphics.DpiX), layout scale $layoutScale" } finally { $graphics.Dispose() }

    foreach ($locale in 'vi','en') {
        $config.Lang = $locale
        $type.GetMethod('ApplyLanguage', $flags).Invoke($form,@())
        if ($themeMenu.Items[1].Text -ne $(if ($locale -eq 'vi') { 'Sáng' } else { 'Light' })) { throw 'Theme labels did not translate.' }
        foreach ($mode in 'auto','light','dark') {
            $menuIndex = [Array]::IndexOf(@('auto','light','dark'), $mode)
            $themeMenu.Items[$menuIndex].PerformClick()
            if ($config.Theme -ne $mode -or !$themeMenu.Items[$menuIndex].Checked -or
                ( @($themeMenu.Items | Select-Object -First 3 | Where-Object Checked).Count -ne 1)) { throw 'Theme selection did not synchronize.' }
            $light = $assembly.GetType('MacVMStudio.MacTheme').GetProperty('Light').GetValue($null,$null)
            if (($mode -eq 'light' -and !$light) -or ($mode -eq 'dark' -and $light)) { throw "Theme $mode did not apply." }
            foreach ($width in 630,820,900,1160,1440) {
                $form.ClientSize = [Drawing.Size]::new([int]($width*$layoutScale),[int](705*$layoutScale))
                foreach ($page in 0,1) {
                    $view.SelectedIndex = $page
                    [Windows.Forms.Application]::DoEvents()
                    $type.GetMethod('LayoutResponsive',$flags).Invoke($form,@())
                    $content = $body.Content
                    $rightBefore = $right.Right
                    $leftBefore = $left.Left
                    $body.ScrollTo([int]::MaxValue)
                    [Windows.Forms.Application]::DoEvents()
                    if ($body.HorizontalScroll.Visible -or $content.Left -ne 0 -or $left.Left -ne $leftBefore -or $right.Right -ne $rightBefore) {
                        throw "Horizontal shift or overflow at $width in $locale/$mode/$page."
                    }
                    if ($left.Left -ne ($content.ClientSize.Width - $right.Right)) { throw 'Body gutters are uneven.' }
                    if (($body.ScrollOffset + $body.Height) -lt $right.Bottom) { throw 'The console bottom is unreachable.' }
                    $body.ScrollTo(0)
                    [Windows.Forms.Application]::DoEvents()
                    foreach ($item in @($themeButton, $language) + $status + $brand) { Assert-Bounds $item }
                    if ($language.Height -ne $themeButton.Height -or $language.Top -ne $themeButton.Top) {
                        throw 'Theme and language controls have uneven bounds.'
                    }
                    $statusY = $status[0].Top
                    foreach ($pill in $status) {
                        if ($pill.Height -ne $language.Height -or $pill.Top -ne $statusY) { throw 'Status pills are uneven.' }
                    }
                    $gaps = @(($status[1].Left-$status[0].Right), ($status[2].Left-$status[1].Right), ($language.Left-$themeButton.Right))
                    if ($gaps[0] -le 0 -or ( @($gaps | Select-Object -Unique).Count -ne 1)) { throw 'Header gaps are uneven.' }
                    if ($statusY -eq $language.Top -and ($themeButton.Left-$status[2].Right) -ne $gaps[0]) {
                        throw 'Status and preferences are unevenly spaced.'
                    }
                    if ($statusY -ne $language.Top -and $statusY -lt $language.Bottom) { throw 'Wrapped header rows overlap.' }
                    if ($brand[1].Left -ne $brand[2].Left -or $brand[1].Bottom -ge $brand[2].Top) { throw 'Brand labels overlap.' }
                    Assert-Bounds (Get-Field '_lblFooterCredits')
                    foreach ($stepper in @((Get-Field '_stpCores'), (Get-Field '_stpRam'), (Get-Field '_stpDisk'))) {
                        foreach ($button in $stepper.Controls) { Assert-Bounds $button }
                        if ($stepper.Controls[0].Right -ge $stepper.Controls[1].Left) { throw 'Stepper buttons overlap.' }
                    }
                    $consoleTitle = Get-Field '_lblConsoleHeader'
                    $copy = Get-Field '_btnCopyLog'
                    if ($consoleTitle.Bottom -gt $copy.Top) { throw 'Console title overlaps the toolbar.' }
                    if ($width -lt 1100 -and ($left.Bottom -gt $right.Top -or $left.Left -ne $right.Left)) { throw 'Stacked cards overlap.' }
                    if ($width -ge 1100 -and $left.Right -gt $right.Left) { throw 'Side-by-side cards overlap.' }
                    if ($page -eq 1) {
                        Assert-Bounds (Get-Field '_cardTune')
                        foreach ($pair in @(@('_lblMacOsRow','_cbMacOS'), @('_lblLocalPathRow','_txtLocalImage'),
                                           @('_lblResDiskRow','_stpDisk'), @('_lblGraphics','_btnApplyGraphics'))) {
                            $label = Get-Field $pair[0]
                            $control = Get-Field $pair[1]
                            if ([Math]::Abs($label.Top+$label.Height/2-$control.Top-$control.Height/2) -gt 1) {
                                throw "Settings row is off-center: $($pair[1])."
                            }
                        }
                        Assert-Bounds (Get-Field '_txtQemu')
                        Assert-Bounds (Get-Field '_btnDefaultQemu')
                    }
                    if ($ScreenshotDirectory -and $width -eq 1160 -and $locale -eq 'vi' -and $mode -ne 'auto') {
                        if ($page -eq 1) { $body.ScrollTo([int](170*$layoutScale)) }
                        Save-Snapshot "$mode-$page"
                        $body.ScrollTo(0)
                    }
                }
            }
        }
    }

    $engine = $type.GetMethod('SelectedQemuPath',$flags).Invoke($form,@())
    if ($env:LOCALAPPDATA -and (Test-Path -LiteralPath $engine)) {
        $command = $type.GetMethod('ReimsCommand',$flags).Invoke($form,@('doctor'))
        if ($command.EnvironmentVariables['REIMS_CTL_QEMU'] -ne $engine) { throw 'Installed QEMU was not passed to Reims.' }
        $config.QemuPath = (Get-Item -LiteralPath $engine).FullName
        $command = $type.GetMethod('ReimsCommand',$flags).Invoke($form,@('start macos-vm'))
        if ($command.EnvironmentVariables['REIMS_CTL_QEMU'] -ne $config.QemuPath) { throw 'The custom QEMU path was ignored.' }
        "QEMU linked: $engine"
    }
    'Layout, language, theme and QEMU checks passed.'
} finally {
    $form.Dispose()
}
