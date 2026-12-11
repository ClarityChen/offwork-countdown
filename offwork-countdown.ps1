$ErrorActionPreference = 'Stop'

try {
    Add-Type -AssemblyName System.Windows.Forms
    Add-Type -AssemblyName System.Drawing
    [System.Windows.Forms.Application]::EnableVisualStyles()

    $statePath = Join-Path $env:APPDATA 'OffworkCountdownWidget.json'
    $state = @{
        OffHour = 18
        OffMinute = 0
        StartHour = 9
        StartMinute = 0
        MonthlySalary = 0
        WorkDays = 22
        WorkdayOnly = $true
        Left = $null
        Top = $null
        SettingsOpen = $false
    }

    if (Test-Path -LiteralPath $statePath) {
        try {
            $saved = Get-Content -LiteralPath $statePath -Raw -Encoding UTF8 | ConvertFrom-Json
            if ($null -ne $saved.OffHour) { $state.OffHour = [int]$saved.OffHour }
            if ($null -ne $saved.OffMinute) { $state.OffMinute = [int]$saved.OffMinute }
            if ($null -ne $saved.StartHour) { $state.StartHour = [int]$saved.StartHour }
            if ($null -ne $saved.StartMinute) { $state.StartMinute = [int]$saved.StartMinute }
            if ($null -ne $saved.MonthlySalary) { $state.MonthlySalary = [double]$saved.MonthlySalary }
            if ($null -ne $saved.WorkDays) { $state.WorkDays = [int]$saved.WorkDays }
            if ($null -ne $saved.WorkdayOnly) { $state.WorkdayOnly = [bool]$saved.WorkdayOnly }
            if ($null -ne $saved.Left) { $state.Left = [int]$saved.Left }
            if ($null -ne $saved.Top) { $state.Top = [int]$saved.Top }
            if ($null -ne $saved.SettingsOpen) { $state.SettingsOpen = [bool]$saved.SettingsOpen }
        }
        catch {
            # 配置损坏时使用默认值，不影响启动。
        }
    }

    function Save-State {
        if ($null -ne $form) {
            $state.Left = [int]$form.Left
            $state.Top = [int]$form.Top
        }
        $state | ConvertTo-Json | Set-Content -LiteralPath $statePath -Encoding UTF8
    }

    function Update-Countdown {
        $now = Get-Date
        Update-Income
        $target = Get-Date -Year $now.Year -Month $now.Month -Day $now.Day -Hour $state.OffHour -Minute $state.OffMinute -Second 0 -Millisecond 0

        if ($target -le $now) {
            $target = $target.AddDays(1)
        }

        if ($state.WorkdayOnly) {
            while ($target.DayOfWeek -eq 'Saturday' -or $target.DayOfWeek -eq 'Sunday') {
                $target = $target.AddDays(1)
            }
        }

        $diff = $target - $now

        if ($diff.TotalMilliseconds -le 0) {
            $countdownLabel.Text = '00:00:00'
            $targetLabel.Text = '已下班，等待下一次目标时间'
            return
        }

        $hours = [int][Math]::Floor($diff.TotalHours)
        $minutes = [int][Math]::Floor($diff.TotalMinutes) % 60
        $seconds = [int][Math]::Floor($diff.TotalSeconds) % 60

        $countdownLabel.Text = '{0:00}:{1:00}:{2:00}' -f $hours, $minutes, $seconds
        $targetLabel.Text = '距离 ' + $target.ToString('yyyy-MM-dd HH:mm') + ' 下班'
    }

    function Get-TodayWorkSeconds {
        $now = Get-Date
        $start = Get-Date -Year $now.Year -Month $now.Month -Day $now.Day -Hour $state.StartHour -Minute $state.StartMinute -Second 0 -Millisecond 0
        $end = Get-Date -Year $now.Year -Month $now.Month -Day $now.Day -Hour $state.OffHour -Minute $state.OffMinute -Second 0 -Millisecond 0

        if ($end -le $start) {
            $end = $start.AddHours(8)
        }

        if ($state.WorkdayOnly -and ($now.DayOfWeek -eq 'Saturday' -or $now.DayOfWeek -eq 'Sunday')) {
            return 0
        }

        if ($now -le $start) {
            return 0
        }

        if ($now -ge $end) {
            return [Math]::Max(0, ($end - $start).TotalSeconds)
        }

        return [Math]::Max(0, ($now - $start).TotalSeconds)
    }

    function Update-Income {
        if ($state.MonthlySalary -le 0) {
            $incomeLabel.Text = '每秒 -- 元'
            $earnedLabel.Text = '今日已赚 -- 元'
            return
        }

        $now = Get-Date
        $start = Get-Date -Year $now.Year -Month $now.Month -Day $now.Day -Hour $state.StartHour -Minute $state.StartMinute -Second 0 -Millisecond 0
        $end = Get-Date -Year $now.Year -Month $now.Month -Day $now.Day -Hour $state.OffHour -Minute $state.OffMinute -Second 0 -Millisecond 0

        if ($end -le $start) {
            $end = $start.AddHours(8)
        }

        $dailySeconds = [Math]::Max(1, ($end - $start).TotalSeconds)
        $monthlySeconds = [Math]::Max(1, $state.WorkDays * $dailySeconds)
        $perSecond = $state.MonthlySalary / $monthlySeconds
        $workSeconds = Get-TodayWorkSeconds
        $todayEarned = $perSecond * $workSeconds

        $incomeLabel.Text = '每秒 {0:N4} 元' -f $perSecond
        $earnedLabel.Text = '今日已赚 {0:N2} 元' -f $todayEarned
    }

    function Apply-OffTimeSetting {
        if ($timeBox.Text -match '^([01]?\d|2[0-3]):([0-5]\d)$') {
            $state.OffHour = [int]$Matches[1]
            $state.OffMinute = [int]$Matches[2]
            Save-State
            Update-Countdown
        }
        else {
            $timeBox.Text = '{0:00}:{1:00}' -f $state.OffHour, $state.OffMinute
        }
    }

    function Apply-StartTimeSetting {
        if ($startBox.Text -match '^([01]?\d|2[0-3]):([0-5]\d)$') {
            $state.StartHour = [int]$Matches[1]
            $state.StartMinute = [int]$Matches[2]
            Save-State
            Update-Countdown
        }
        else {
            $startBox.Text = '{0:00}:{1:00}' -f $state.StartHour, $state.StartMinute
        }
    }

    function Apply-SalarySetting {
        $salaryText = $salaryBox.Text.Trim()
        if ($salaryText -match '^\d+(\.\d{1,2})?$') {
            $state.MonthlySalary = [double]$salaryText
            Save-State
            Update-Countdown
        }
        else {
            $salaryBox.Text = '{0:0.##}' -f $state.MonthlySalary
        }
    }

    $form = New-Object System.Windows.Forms.Form
    $form.Text = '下班倒计时'
    $form.Width = 300
    $form.FormBorderStyle = 'None'
    $form.TopMost = $true
    $form.ShowInTaskbar = $true
    $form.MinimizeBox = $false
    $form.MaximizeBox = $false
    $form.StartPosition = 'Manual'
    $form.BackColor = [System.Drawing.Color]::FromArgb(34, 37, 42)
    $form.ForeColor = [System.Drawing.Color]::FromArgb(244, 241, 234)

    if ($null -ne $state.Left -and $null -ne $state.Top) {
        $form.Left = $state.Left
        $form.Top = $state.Top
    }
    else {
        $form.Left = 80
        $form.Top = 80
    }

    $titleLabel = New-Object System.Windows.Forms.Label
    $titleLabel.Text = '下班倒计时'
    $titleLabel.Location = New-Object System.Drawing.Point(16, 12)
    $titleLabel.Size = New-Object System.Drawing.Size(140, 24)
    $titleLabel.Font = New-Object System.Drawing.Font('Microsoft YaHei', 10, [System.Drawing.FontStyle]::Bold)
    $titleLabel.BackColor = [System.Drawing.Color]::Transparent

    $settingsBtn = New-Object System.Windows.Forms.Button
    $settingsBtn.Text = '设置'
    $settingsBtn.Location = New-Object System.Drawing.Point(206, 10)
    $settingsBtn.Size = New-Object System.Drawing.Size(34, 28)
    $settingsBtn.FlatStyle = 'Flat'
    $settingsBtn.BackColor = [System.Drawing.Color]::FromArgb(43, 47, 53)
    $settingsBtn.ForeColor = [System.Drawing.Color]::FromArgb(169, 164, 154)
    $settingsBtn.FlatAppearance.BorderSize = 0

    $closeBtn = New-Object System.Windows.Forms.Button
    $closeBtn.Text = '×'
    $closeBtn.Location = New-Object System.Drawing.Point(248, 10)
    $closeBtn.Size = New-Object System.Drawing.Size(28, 28)
    $closeBtn.FlatStyle = 'Flat'
    $closeBtn.BackColor = [System.Drawing.Color]::Transparent
    $closeBtn.ForeColor = [System.Drawing.Color]::FromArgb(169, 164, 154)
    $closeBtn.FlatAppearance.BorderSize = 0
    $closeBtn.Font = New-Object System.Drawing.Font('Microsoft YaHei', 12)

    $countdownLabel = New-Object System.Windows.Forms.Label
    $countdownLabel.Text = '00:00:00'
    $countdownLabel.Location = New-Object System.Drawing.Point(10, 36)
    $countdownLabel.Size = New-Object System.Drawing.Size(280, 38)
    $countdownLabel.TextAlign = 'MiddleCenter'
    $countdownLabel.ForeColor = [System.Drawing.Color]::FromArgb(255, 209, 102)
    $countdownLabel.Font = New-Object System.Drawing.Font('Consolas', 16, [System.Drawing.FontStyle]::Bold)

    $targetLabel = New-Object System.Windows.Forms.Label
    $targetLabel.Text = '距离 --:-- 下班'
    $targetLabel.Location = New-Object System.Drawing.Point(10, 78)
    $targetLabel.Size = New-Object System.Drawing.Size(280, 20)
    $targetLabel.TextAlign = 'MiddleCenter'
    $targetLabel.ForeColor = [System.Drawing.Color]::FromArgb(169, 164, 154)
    $targetLabel.Font = New-Object System.Drawing.Font('Microsoft YaHei', 9)

    $incomeLabel = New-Object System.Windows.Forms.Label
    $incomeLabel.Text = '每秒 -- 元'
    $incomeLabel.Location = New-Object System.Drawing.Point(10, 106)
    $incomeLabel.Size = New-Object System.Drawing.Size(280, 20)
    $incomeLabel.TextAlign = 'MiddleCenter'
    $incomeLabel.ForeColor = [System.Drawing.Color]::FromArgb(180, 220, 160)
    $incomeLabel.Font = New-Object System.Drawing.Font('Microsoft YaHei', 9)

    $earnedLabel = New-Object System.Windows.Forms.Label
    $earnedLabel.Text = '今日已赚 -- 元'
    $earnedLabel.Location = New-Object System.Drawing.Point(10, 130)
    $earnedLabel.Size = New-Object System.Drawing.Size(280, 20)
    $earnedLabel.TextAlign = 'MiddleCenter'
    $earnedLabel.ForeColor = [System.Drawing.Color]::FromArgb(244, 241, 234)
    $earnedLabel.Font = New-Object System.Drawing.Font('Microsoft YaHei', 9, [System.Drawing.FontStyle]::Bold)

    $settingsPanel = New-Object System.Windows.Forms.Panel
    $settingsPanel.Location = New-Object System.Drawing.Point(16, 158)
    $settingsPanel.Size = New-Object System.Drawing.Size(268, 124)
    $settingsPanel.BackColor = [System.Drawing.Color]::Transparent
    $settingsPanel.Visible = $state.SettingsOpen

    $salaryLabel = New-Object System.Windows.Forms.Label
    $salaryLabel.Text = '月薪(元)'
    $salaryLabel.Location = New-Object System.Drawing.Point(0, 6)
    $salaryLabel.Size = New-Object System.Drawing.Size(70, 24)
    $salaryLabel.ForeColor = [System.Drawing.Color]::FromArgb(169, 164, 154)

    $salaryBox = New-Object System.Windows.Forms.TextBox
    $salaryBox.Location = New-Object System.Drawing.Point(80, 2)
    $salaryBox.Size = New-Object System.Drawing.Size(100, 28)
    $salaryBox.BackColor = [System.Drawing.Color]::FromArgb(43, 47, 53)
    $salaryBox.ForeColor = [System.Drawing.Color]::FromArgb(244, 241, 234)
    $salaryBox.BorderStyle = 'FixedSingle'
    $salaryBox.Text = '{0:0.##}' -f $state.MonthlySalary

    $startLabel = New-Object System.Windows.Forms.Label
    $startLabel.Text = '上班时间'
    $startLabel.Location = New-Object System.Drawing.Point(0, 38)
    $startLabel.Size = New-Object System.Drawing.Size(70, 24)
    $startLabel.ForeColor = [System.Drawing.Color]::FromArgb(169, 164, 154)

    $startBox = New-Object System.Windows.Forms.TextBox
    $startBox.Location = New-Object System.Drawing.Point(80, 34)
    $startBox.Size = New-Object System.Drawing.Size(100, 28)
    $startBox.BackColor = [System.Drawing.Color]::FromArgb(43, 47, 53)
    $startBox.ForeColor = [System.Drawing.Color]::FromArgb(244, 241, 234)
    $startBox.BorderStyle = 'FixedSingle'
    $startBox.Text = '{0:00}:{1:00}' -f $state.StartHour, $state.StartMinute

    $timeLabel = New-Object System.Windows.Forms.Label
    $timeLabel.Text = '下班时间'
    $timeLabel.Location = New-Object System.Drawing.Point(0, 70)
    $timeLabel.Size = New-Object System.Drawing.Size(70, 24)
    $timeLabel.ForeColor = [System.Drawing.Color]::FromArgb(169, 164, 154)

    $timeBox = New-Object System.Windows.Forms.TextBox
    $timeBox.Location = New-Object System.Drawing.Point(80, 66)
    $timeBox.Size = New-Object System.Drawing.Size(100, 28)
    $timeBox.BackColor = [System.Drawing.Color]::FromArgb(43, 47, 53)
    $timeBox.ForeColor = [System.Drawing.Color]::FromArgb(244, 241, 234)
    $timeBox.BorderStyle = 'FixedSingle'
    $timeBox.Text = '{0:00}:{1:00}' -f $state.OffHour, $state.OffMinute

    $workdayBox = New-Object System.Windows.Forms.CheckBox
    $workdayBox.Text = '仅计算工作日'
    $workdayBox.Location = New-Object System.Drawing.Point(0, 102)
    $workdayBox.AutoSize = $true
    $workdayBox.Checked = $state.WorkdayOnly
    $workdayBox.ForeColor = [System.Drawing.Color]::FromArgb(169, 164, 154)
    $workdayBox.BackColor = [System.Drawing.Color]::Transparent

    $settingsPanel.Controls.Add($salaryLabel)
    $settingsPanel.Controls.Add($salaryBox)
    $settingsPanel.Controls.Add($startLabel)
    $settingsPanel.Controls.Add($startBox)
    $settingsPanel.Controls.Add($timeLabel)
    $settingsPanel.Controls.Add($timeBox)
    $settingsPanel.Controls.Add($workdayBox)

    $form.Controls.Add($titleLabel)
    $form.Controls.Add($settingsBtn)
    $form.Controls.Add($closeBtn)
    $form.Controls.Add($countdownLabel)
    $form.Controls.Add($targetLabel)
    $form.Controls.Add($incomeLabel)
    $form.Controls.Add($earnedLabel)
    $form.Controls.Add($settingsPanel)

    if ($state.SettingsOpen) {
        $form.ClientSize = New-Object System.Drawing.Size(300, 296)
    }
    else {
        $form.ClientSize = New-Object System.Drawing.Size(300, 160)
    }

    $script:isDragging = $false
    $script:dragOffset = New-Object System.Drawing.Point(0, 0)
    $dragControls = @($form, $titleLabel, $countdownLabel, $targetLabel, $incomeLabel, $earnedLabel, $settingsPanel)

    foreach ($control in $dragControls) {
        $control.Add_MouseDown({
            param($sender, $e)
            if ($e.Button -eq [System.Windows.Forms.MouseButtons]::Left) {
                $script:isDragging = $true
                $script:dragOffset = New-Object System.Drawing.Point($e.X, $e.Y)
            }
        })

        $control.Add_MouseMove({
            param($sender, $e)
            if ($script:isDragging) {
                $form.Left = $e.X + $form.Left - $script:dragOffset.X
                $form.Top = $e.Y + $form.Top - $script:dragOffset.Y
            }
        })

        $control.Add_MouseUp({
            param($sender, $e)
            $script:isDragging = $false
            Save-State
        })
    }

    $settingsBtn.Add_Click({
        $state.SettingsOpen = -not $state.SettingsOpen
        $settingsPanel.Visible = $state.SettingsOpen
        if ($state.SettingsOpen) {
            $form.ClientSize = New-Object System.Drawing.Size(300, 296)
        }
        else {
            $form.ClientSize = New-Object System.Drawing.Size(300, 160)
        }
        Save-State
    })

    $closeBtn.Add_Click({ $form.Close() })

    $timeBox.Add_LostFocus({ Apply-OffTimeSetting })

    $timeBox.Add_KeyDown({
        param($sender, $e)
        if ($e.KeyCode -eq [System.Windows.Forms.Keys]::Return) {
            Apply-OffTimeSetting
        }
    })

    $startBox.Add_LostFocus({ Apply-StartTimeSetting })

    $startBox.Add_KeyDown({
        param($sender, $e)
        if ($e.KeyCode -eq [System.Windows.Forms.Keys]::Return) {
            Apply-StartTimeSetting
        }
    })

    $salaryBox.Add_LostFocus({ Apply-SalarySetting })

    $salaryBox.Add_KeyDown({
        param($sender, $e)
        if ($e.KeyCode -eq [System.Windows.Forms.Keys]::Return) {
            Apply-SalarySetting
        }
    })

    $workdayBox.Add_CheckedChanged({
        $state.WorkdayOnly = [bool]$workdayBox.Checked
        Save-State
        Update-Countdown
    })

    $form.Add_FormClosing({ Save-State })

    $timer = New-Object System.Windows.Forms.Timer
    $timer.Interval = 1000
    $timer.Add_Tick({ Update-Countdown })
    $timer.Start()

    Update-Countdown
    [void]$form.ShowDialog()
}
catch {
    try {
        Add-Type -AssemblyName System.Windows.Forms
        [System.Windows.Forms.MessageBox]::Show($_.Exception.Message, '下班倒计时启动失败', 'OK', 'Error') | Out-Null
    }
    catch {
        Write-Error $_.Exception.Message
    }
    exit 1
}
