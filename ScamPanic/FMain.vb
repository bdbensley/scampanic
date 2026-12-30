Imports System
Imports System.Collections.Generic
Imports System.Diagnostics
Imports System.Drawing
Imports System.IO
Imports System.Runtime.InteropServices
Imports System.Text
Imports System.Windows.Forms
Imports Microsoft.Win32

Namespace ScamPanic

    Public Class FMain
        Inherits Form

        Private WithEvents btnPanic As New Button()
        Private WithEvents btnReportGoogle As New Button()
        Private WithEvents btnReportMs As New Button()
        Private WithEvents btnReportFtc As New Button()
        Private WithEvents btnBlock As New Button()
        Private WithEvents btnUnblock As New Button()
        Private WithEvents btnShortcut As New Button()
        Private WithEvents btnAbout As New Button()
        Private WithEvents btnAutostart As New Button()
        Private WithEvents btnPath As New Button()
        Private panicOnLoad As Boolean = False
        Private detector As New Logic.PanicSequenceDetector()
        Private hookId As IntPtr = IntPtr.Zero
        Private hookProc As LowLevelKeyboardProc
        Private watchdog As New Timer()
        Private lastWatchdogPrompt As DateTime = DateTime.MinValue
        Private lastWatchdogTitle As String = ""
        Private modCtrl, modAlt, modShift, modWin As Boolean
        Private WithEvents lstUrls As New ListBox()
        Private txtLog As New TextBox()
        Private lblStatus As New Label()
        Private tray As New NotifyIcon()
        Private lastDomain As String = ""

        <DllImport("user32.dll")>
        Private Shared Function RegisterHotKey(hWnd As IntPtr, id As Integer,
                                               fsModifiers As Integer,
                                               vk As Integer) As Boolean
        End Function
        <DllImport("user32.dll")>
        Private Shared Function UnregisterHotKey(hWnd As IntPtr, id As Integer) As Boolean
        End Function
        Private Const WM_HOTKEY As Integer = &H312
        Private Const MOD_CONTROL As Integer = &H2
        Private Const MOD_ALT As Integer = &H1
        Private Const MOD_SHIFT As Integer = &H4
        Private Const MOD_WIN As Integer = &H8
        Private Const WH_KEYBOARD_LL As Integer = 13
        Private Const WM_KEYDOWN As Integer = &H100
        Private Const WM_SYSKEYDOWN As Integer = &H104
        Private Const WM_KEYUP As Integer = &H101
        Private Const WM_SYSKEYUP As Integer = &H105
        Private Delegate Function LowLevelKeyboardProc(
            nCode As Integer, wParam As IntPtr, lParam As IntPtr) As IntPtr
        <DllImport("user32.dll")>
        Private Shared Function SetWindowsHookEx(idHook As Integer,
            lpfn As LowLevelKeyboardProc, hMod As IntPtr,
            dwThreadId As Integer) As IntPtr
        End Function
        <DllImport("user32.dll")>
        Private Shared Function UnhookWindowsHookEx(hhk As IntPtr) As Boolean
        End Function
        <DllImport("user32.dll")>
        Private Shared Function CallNextHookEx(hhk As IntPtr, nCode As Integer,
            wParam As IntPtr, lParam As IntPtr) As IntPtr
        End Function
        <DllImport("kernel32.dll")>
        Private Shared Function GetModuleHandle(lpModuleName As String) As IntPtr
        End Function
        <DllImport("user32.dll")>
        Private Shared Function GetForegroundWindow() As IntPtr
        End Function
        <DllImport("user32.dll", CharSet:=CharSet.Auto)>
        Private Shared Function GetWindowText(hWnd As IntPtr,
            text As StringBuilder, count As Integer) As Integer
        End Function
        <DllImport("user32.dll")>
        Private Shared Function GetWindowThreadProcessId(hWnd As IntPtr,
            ByRef lpdwProcessId As Integer) As Integer
        End Function
        <DllImport("user32.dll")>
        Private Shared Function GetWindowRect(hWnd As IntPtr,
            ByRef rect As RECT) As Boolean
        End Function
        <DllImport("user32.dll")>
        Private Shared Function SetWindowPos(hWnd As IntPtr,
            hWndInsertAfter As IntPtr, x As Integer, y As Integer,
            cx As Integer, cy As Integer, flags As Integer) As Boolean
        End Function
        <DllImport("user32.dll", CharSet:=CharSet.Auto)>
        Private Shared Function SendMessageTimeout(hWnd As IntPtr,
            msg As Integer, wParam As IntPtr, lParam As String,
            flags As Integer, timeout As Integer,
            ByRef result As IntPtr) As IntPtr
        End Function
        Private Structure RECT
            Public Left, Top, Right, Bottom As Integer
        End Structure
        Private Shared ReadOnly HWND_TOPMOST As New IntPtr(-1)
        Private Const SWP_NOMOVE As Integer = &H2
        Private Const SWP_NOSIZE As Integer = &H1
        Private Const SWP_SHOWWINDOW As Integer = &H40

        Public Sub New(Optional panicNow As Boolean = False)
            panicOnLoad = panicNow
            Text = "ScamPanic — fake virus warning? Press the button."
            Width = 760 : Height = 700
            MinimumSize = New Size(640, 520)
            Font = New Font("Segoe UI", 10)
            StartPosition = FormStartPosition.CenterScreen

            Dim top As New Label With {
                .Text = "Fake Microsoft / virus warning locking your browser?" & vbCrLf &
                        "Do NOT call the number. Tap Esc 5 times fast, or Ctrl+Alt+P.",
                .Dock = DockStyle.Top, .Height = 52, .TextAlign = ContentAlignment.MiddleCenter,
                .Font = New Font("Segoe UI", 12, FontStyle.Bold)}
            Controls.Add(top)

            btnPanic.Text = "PANIC — close browsers and stop the scam page"
            btnPanic.Dock = DockStyle.Top : btnPanic.Height = 64
            btnPanic.BackColor = Color.Firebrick : btnPanic.ForeColor = Color.White
            btnPanic.Font = New Font("Segoe UI", 15, FontStyle.Bold)
            Controls.Add(btnPanic)
            btnPanic.BringToFront() : top.BringToFront()

            Dim lbl As New Label With {
                .Text = "Addresses found in the browser session (scam-looking first — pick the right one):",
                .Dock = DockStyle.Top, .Height = 24}
            Controls.Add(lbl)
            lstUrls.Dock = DockStyle.Top : lstUrls.Height = 110
            Controls.Add(lstUrls)

            Dim row As New FlowLayoutPanel With {.Dock = DockStyle.Top, .Height = 122}
            For Each b In {btnReportGoogle, btnReportMs, btnReportFtc,
                           btnBlock, btnUnblock, btnShortcut, btnAutostart, btnPath,
                           btnAbout}
                b.Width = 228 : b.Height = 36
                row.Controls.Add(b)
            Next
            btnReportGoogle.Text = "Report to Google Safe Browsing"
            btnReportMs.Text = "Report to Microsoft (scam)"
            btnReportFtc.Text = "Report to FTC"
            btnBlock.Text = "Block this site (hosts file)"
            btnUnblock.Text = "Undo hosts block"
            btnShortcut.Text = "Desktop PANIC shortcut (Ctrl+Alt+P)"
            btnAutostart.Text = "Start with Windows: checking..."
            btnPath.Text = "Add ScamPanic to PATH: checking..."
            btnAbout.Text = "About / Terms"
            Controls.Add(row)

            lblStatus.Dock = DockStyle.Top : lblStatus.Height = 96
            lblStatus.Text = "Ready. " & Logic.TriggerHelpText()
            Controls.Add(lblStatus)

            txtLog.Multiline = True : txtLog.ReadOnly = True
            txtLog.ScrollBars = ScrollBars.Vertical
            txtLog.Dock = DockStyle.Fill
            txtLog.Font = New Font("Consolas", 9.5)
            Controls.Add(txtLog)
            txtLog.BringToFront()

            tray.Text = "ScamPanic — tap Esc 5x or Ctrl+Alt+P"
            tray.Icon = SystemIcons.Warning
            tray.Visible = True
            Dim menu As New ContextMenuStrip()
            menu.Items.Add("PANIC now", Nothing, Sub(s, e) DoPanic())
            menu.Items.Add("Open ScamPanic", Nothing, Sub(s, e) ShowWindow())
            menu.Items.Add("Exit", Nothing, Sub(s, e) Close())
            tray.ContextMenuStrip = menu
            AddHandler tray.DoubleClick, Sub(s, e) ShowWindow()
        End Sub

        Protected Overrides Sub OnLoad(e As EventArgs)
            MyBase.OnLoad(e)
            ' Layer 1: registered hotkeys (fast path when they reach us).
            RegisterHotKey(Handle, 1, MOD_CONTROL Or MOD_ALT, CInt(Keys.P))
            RegisterHotKey(Handle, 2, MOD_WIN Or MOD_SHIFT, CInt(Keys.P))
            RegisterHotKey(Handle, 3, MOD_CONTROL Or MOD_ALT, CInt(Keys.Escape))
            ' Layer 2: low-level keyboard hook. Sees keys before the
            ' foreground app, including over fullscreen/Keyboard-Lock
            ' scam pages that swallow ordinary hotkeys. It can never
            ' see Ctrl+Alt+Delete (secure attention sequence).
            ' The callback must return fast or Windows removes the
            ' hook, so it only records state and posts the panic.
            hookProc = AddressOf KeyboardHook
            hookId = SetWindowsHookEx(WH_KEYBOARD_LL, hookProc,
                                      GetModuleHandle(Nothing), 0)
            If hookId = IntPtr.Zero Then
                Log("Keyboard hook could not be installed; hotkeys " &
                    "and the watchdog are still active.")
            End If
            ' Layer 3: watchdog for the scam window itself, in case
            ' every key is swallowed.
            watchdog.Interval = 1000
            AddHandler watchdog.Tick, AddressOf WatchdogTick
            watchdog.Start()
            RefreshAutostartButton()
            RefreshPathButton()
            If panicOnLoad Then
                BeginInvoke(Sub() DoPanic())
            End If
        End Sub

        Private Function KeyboardHook(nCode As Integer, wParam As IntPtr,
                                      lParam As IntPtr) As IntPtr
            If nCode >= 0 Then
                Dim vk = Marshal.ReadInt32(lParam)
                Dim down = wParam.ToInt32() = WM_KEYDOWN OrElse
                           wParam.ToInt32() = WM_SYSKEYDOWN
                Dim up = wParam.ToInt32() = WM_KEYUP OrElse
                         wParam.ToInt32() = WM_SYSKEYUP
                If vk = &HA2 OrElse vk = &HA3 OrElse vk = &H11 Then modCtrl = down
                If vk = &HA4 OrElse vk = &HA5 OrElse vk = &H12 Then modAlt = down
                If vk = &HA0 OrElse vk = &HA1 OrElse vk = &H10 Then modShift = down
                If vk = &H5B OrElse vk = &H5C Then modWin = down
                If down AndAlso detector.Feed(vk, modCtrl, modAlt,
                        modShift, modWin,
                        DateTime.UtcNow.Ticks \ TimeSpan.TicksPerMillisecond) Then
                    BeginInvoke(Sub()
                                    ShowTopmost()
                                    DoPanic()
                                End Sub)
                    ' Swallow the completing key so the scam page
                    ' does not also act on it.
                    Return New IntPtr(1)
                End If
            End If
            Return CallNextHookEx(hookId, nCode, wParam, lParam)
        End Function

        Private Sub ShowTopmost()
            Show() : WindowState = FormWindowState.Normal
            SetWindowPos(Handle, HWND_TOPMOST, 0, 0, 0, 0,
                         SWP_NOMOVE Or SWP_NOSIZE Or SWP_SHOWWINDOW)
            Activate() : BringToFront()
        End Sub

        Private Sub WatchdogTick(sender As Object, e As EventArgs)
            Try
                Dim hwnd = GetForegroundWindow()
                If hwnd = IntPtr.Zero OrElse hwnd = Handle Then Return
                Dim pid As Integer = 0
                GetWindowThreadProcessId(hwnd, pid)
                If pid = Process.GetCurrentProcess().Id Then Return
                Dim procName = ""
                Try : procName = Process.GetProcessById(pid).ProcessName
                Catch : Return
                End Try
                Dim sb As New StringBuilder(512)
                GetWindowText(hwnd, sb, sb.Capacity)
                Dim title = sb.ToString()
                Dim r As RECT
                Dim fullscreen = False
                If GetWindowRect(hwnd, r) Then
                    Dim scr = Screen.FromHandle(hwnd).Bounds
                    fullscreen = r.Left <= scr.Left AndAlso
                                 r.Top <= scr.Top AndAlso
                                 r.Right >= scr.Right AndAlso
                                 r.Bottom >= scr.Bottom
                End If
                If Not Logic.IsScamWindow(title, procName, fullscreen) Then Return
                If title = lastWatchdogTitle AndAlso
                   (DateTime.Now - lastWatchdogPrompt).TotalMinutes < 5 Then Return
                lastWatchdogTitle = title
                lastWatchdogPrompt = DateTime.Now
                Log("Watchdog: fullscreen browser window looks like a " &
                    "scam warning: " & title)
                ShowTopmost()
                DoPanic()
            Catch
                ' Watchdog must never crash the tray app.
            End Try
        End Sub

        Private Function AutostartEnabled() As Boolean
            Try
                Using key = Registry.CurrentUser.OpenSubKey(
                        "Software\Microsoft\Windows\CurrentVersion\Run")
                    Return key IsNot Nothing AndAlso
                           key.GetValue("ScamPanic") IsNot Nothing
                End Using
            Catch
                Return False
            End Try
        End Function

        Private Sub RefreshAutostartButton()
            RefreshPathButton()
            btnAutostart.Text = "Start with Windows: " &
                If(AutostartEnabled(), "ON (click to turn off)",
                                       "OFF (click to turn on)")
        End Sub

        Private Sub btnAutostart_Click(s As Object, e As EventArgs) _
                Handles btnAutostart.Click
            Try
                Using key = Registry.CurrentUser.CreateSubKey(
                        "Software\Microsoft\Windows\CurrentVersion\Run")
                    If AutostartEnabled() Then
                        key.DeleteValue("ScamPanic", False)
                        Log("Start with Windows turned off.")
                    Else
                        key.SetValue("ScamPanic",
                            ChrW(34) & Application.ExecutablePath & ChrW(34))
                        Log("Start with Windows turned on — ScamPanic " &
                            "will be in the tray before any scam page.")
                    End If
                End Using
            Catch ex As Exception
                MessageBox.Show("Could not change the startup setting: " &
                                ex.Message, "ScamPanic")
            End Try
            RefreshAutostartButton()
            RefreshPathButton()
        End Sub


        ' ---- user PATH (Task Manager "Run new task" route) ----
        ' HKCU\Environment is per-user: no administrator rights.
        ' The registry value kind is preserved (usually
        ' ExpandString, so %USERPROFILE% entries keep working),
        ' and WM_SETTINGCHANGE tells Explorer and other shells to
        ' pick up the new PATH for programs they launch next.
        ' Programs already running keep their old environment,
        ' which is why the manual says test once after setup.
        Private Function InstallFolder() As String
            Return Path.GetDirectoryName(Application.ExecutablePath)
        End Function

        Private Function UserPathValue() As String
            Try
                Using key = Registry.CurrentUser.OpenSubKey("Environment")
                    If key Is Nothing Then Return ""
                    Return CStr(key.GetValue("Path", "",
                        RegistryValueOptions.DoNotExpandEnvironmentNames))
                End Using
            Catch
                Return ""
            End Try
        End Function

        Private Function PathEnabled() As Boolean
            Return Logic.PathContains(UserPathValue(), InstallFolder())
        End Function

        Private Sub RefreshPathButton()
            btnPath.Text = If(PathEnabled(),
                "ScamPanic in PATH: ON (click to remove)",
                "Add ScamPanic to PATH (Task Manager route)")
        End Sub

        Private Sub BroadcastEnvironmentChange()
            Try
                Dim result As IntPtr
                SendMessageTimeout(New IntPtr(&HFFFF), &H1A, IntPtr.Zero,
                                   "Environment", &H2, 2000, result)
            Catch
            End Try
        End Sub

        Private Sub btnPath_Click(s As Object, e As EventArgs) _
                Handles btnPath.Click
            Try
                Using key = Registry.CurrentUser.CreateSubKey("Environment")
                    Dim cur = CStr(key.GetValue("Path", "",
                        RegistryValueOptions.DoNotExpandEnvironmentNames))
                    Dim kind = RegistryValueKind.ExpandString
                    Try : kind = key.GetValueKind("Path") : Catch : End Try
                    If PathEnabled() Then
                        key.SetValue("Path",
                            Logic.PathRemove(cur, InstallFolder()), kind)
                        Log("Removed " & InstallFolder() &
                            " from your user PATH. Task Manager " &
                            """Run new task"" will no longer find " &
                            "scampanic by name.")
                        lblStatus.Text = "PATH entry removed. The " &
                            "Esc-five-times and hotkey routes still work."
                    Else
                        key.SetValue("Path",
                            Logic.PathAdd(cur, InstallFolder()), kind)
                        Log("Added " & InstallFolder() &
                            " to your user PATH (no administrator " &
                            "permission needed).")
                        lblStatus.Text = Logic.TaskManagerHelpText()
                    End If
                End Using
                BroadcastEnvironmentChange()
            Catch ex As Exception
                MessageBox.Show("Could not change your user PATH: " &
                                ex.Message, "ScamPanic")
            End Try
            RefreshPathButton()
        End Sub

        Protected Overrides Sub OnFormClosing(e As FormClosingEventArgs)
            UnregisterHotKey(Handle, 1)
            UnregisterHotKey(Handle, 2)
            UnregisterHotKey(Handle, 3)
            If hookId <> IntPtr.Zero Then UnhookWindowsHookEx(hookId)
            watchdog.Stop()
            tray.Visible = False
            MyBase.OnFormClosing(e)
        End Sub

        Protected Overrides Sub WndProc(ByRef m As Message)
            If m.Msg = WM_HOTKEY Then
                ShowTopmost()
                DoPanic()
            End If
            MyBase.WndProc(m)
        End Sub

        Private Sub ShowWindow()
            Show() : WindowState = FormWindowState.Normal : Activate()
        End Sub

        Private Sub Log(text As String)
            txtLog.AppendText(text & vbCrLf)
        End Sub

        Private Function SelectedUrl() As String
            If lstUrls.SelectedItem IsNot Nothing Then Return CStr(lstUrls.SelectedItem)
            If lstUrls.Items.Count > 0 Then Return CStr(lstUrls.Items(0))
            Return ""
        End Function

        ' ---- the panic flow ----
        Private Sub btnPanic_Click(sender As Object, e As EventArgs) Handles btnPanic.Click
            DoPanic()
        End Sub

        Private Sub DoPanic()
            Dim running = RunningBrowsers()
            Dim warn = "This will close " &
                If(running.Count = 0, "your web browsers (none found running right now)",
                   String.Join(", ", running)) &
                " and remove the browser's restore-session so the scam page " &
                "does not come back." & vbCrLf & vbCrLf &
                "Unsaved work in web pages (half-typed forms, documents) will be lost. " &
                "History, bookmarks, passwords and cookies are NOT deleted." & vbCrLf & vbCrLf &
                "Never call the phone number on the warning. Continue?"
            If MessageBox.Show(warn, "ScamPanic", MessageBoxButtons.YesNo,
                               MessageBoxIcon.Warning) <> DialogResult.Yes Then
                lblStatus.Text = "Cancelled — nothing was closed."
                Return
            End If

            ' 1. Capture addresses BEFORE killing: window titles + session files.
            Dim urls As New List(Of String)()
            For Each p In Process.GetProcesses()
                Try
                    If Array.IndexOf(Logic.BrowserProcesses,
                                     p.ProcessName.ToLowerInvariant()) >= 0 AndAlso
                       p.MainWindowTitle <> "" Then
                        Log("Browser window: " & p.ProcessName & " — " & p.MainWindowTitle)
                    End If
                Catch
                End Try
            Next
            For Each f In SessionFiles()
                Try
                    If File.Exists(f) Then
                        urls.AddRange(Logic.ExtractUrls(File.ReadAllBytes(f)))
                    End If
                Catch
                End Try
            Next
            urls = Logic.RankCandidates(Dedupe(urls))
            lstUrls.Items.Clear()
            For Each u In urls : lstUrls.Items.Add(u) : Next
            If lstUrls.Items.Count > 0 Then lstUrls.SelectedIndex = 0
            Dim scamUrl = SelectedUrl()
            lastDomain = Logic.DomainOf(scamUrl)
            Log(If(scamUrl = "", "No address captured from session files.",
                   "Most likely scam address: " & scamUrl))

            ' 2. Kill browsers.
            Dim killed As New List(Of String)()
            For Each procName In Logic.BrowserProcesses
                For Each p In Process.GetProcessesByName(procName)
                    Try
                        p.Kill() : p.WaitForExit(3000)
                        If Not killed.Contains(procName) Then killed.Add(procName)
                    Catch
                    End Try
                Next
            Next
            Log("Browsers closed: " &
                If(killed.Count = 0, "none were running", String.Join(", ", killed)))

            ' 3. Clear restore-session files only.
            Dim cleared = ClearSessions()
            Log("Restore-session files removed: " & cleared &
                " (restore pages will not bring the scam back)")

            ' 4. Log incident.
            Dim entry = Logic.LogEntry(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                                       scamUrl, String.Join(", ", killed),
                                       cleared > 0, False)
            Try
                Dim dir = Path.Combine(Environment.GetFolderPath(
                    Environment.SpecialFolder.ApplicationData), "ScamPanic")
                Directory.CreateDirectory(dir)
                File.AppendAllText(Path.Combine(dir, "incidents.txt"),
                                   entry & vbCrLf)
            Catch
            End Try
            Log(entry)
            lblStatus.Text = "Done. Reopen your browser normally — do not restore pages " &
                "if asked. Then report the site with the buttons above" &
                If(lastDomain <> "", ", and block " & lastDomain & " if you wish.", ".")
        End Sub

        Private Function RunningBrowsers() As List(Of String)
            Dim found As New List(Of String)()
            For Each procName In Logic.BrowserProcesses
                If Process.GetProcessesByName(procName).Length > 0 Then found.Add(procName)
            Next
            Return found
        End Function

        Private Function Dedupe(urls As List(Of String)) As List(Of String)
            Dim seen As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            Dim out As New List(Of String)()
            For Each u In urls
                If seen.Add(u) Then out.Add(u)
            Next
            Return out
        End Function

        ' All session files/folders across Chromium profiles + Firefox.
        Private Function SessionFiles() As List(Of String)
            Dim files As New List(Of String)()
            Dim local = Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData)
            For Each root In Logic.ChromiumProfileRoots(local)
                For Each rel In Logic.ChromiumSessionRelPaths()
                    Dim p = Path.Combine(root, rel)
                    If Directory.Exists(p) Then
                        files.AddRange(Directory.GetFiles(p))
                    ElseIf File.Exists(p) Then
                        files.Add(p)
                    End If
                Next
            Next
            Dim ffRoot = Path.Combine(Environment.GetFolderPath(
                Environment.SpecialFolder.ApplicationData), "Mozilla\Firefox\Profiles")
            If Directory.Exists(ffRoot) Then
                For Each prof As String In Directory.GetDirectories(ffRoot)
                    For Each rel In Logic.FirefoxSessionRelPaths()
                        Dim p = Path.Combine(prof, rel)
                        If Directory.Exists(p) Then
                            files.AddRange(Directory.GetFiles(p))
                        ElseIf File.Exists(p) Then
                            files.Add(p)
                        End If
                    Next
                Next
            End If
            Return files
        End Function

        Private Function ClearSessions() As Integer
            Dim removed = 0
            Dim local = Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData)
            Dim targets As New List(Of String)()
            For Each root In Logic.ChromiumProfileRoots(local)
                For Each rel In Logic.ChromiumSessionRelPaths()
                    targets.Add(Path.Combine(root, rel))
                Next
            Next
            Dim ffRoot = Path.Combine(Environment.GetFolderPath(
                Environment.SpecialFolder.ApplicationData), "Mozilla\Firefox\Profiles")
            If Directory.Exists(ffRoot) Then
                For Each prof As String In Directory.GetDirectories(ffRoot)
                    For Each rel In Logic.FirefoxSessionRelPaths()
                        targets.Add(Path.Combine(prof, rel))
                    Next
                Next
            End If
            For Each t In targets
                If Not Logic.IsSessionPath(t) Then Continue For ' safety net
                Try
                    If Directory.Exists(t) Then
                        Directory.Delete(t, True) : removed += 1
                    ElseIf File.Exists(t) Then
                        File.Delete(t) : removed += 1
                    End If
                Catch ex As Exception
                    Log("Could not remove " & t & " (" & ex.Message & ")")
                End Try
            Next
            Return removed
        End Function

        ' ---- report / block buttons ----
        Private Sub OpenReport(url As String, what As String)
            Dim scam = SelectedUrl()
            If scam <> "" Then
                Try : Clipboard.SetText(scam) : Catch : End Try
                Log(what & " report page opening. The scam address is on your " &
                    "clipboard — paste it into the form: " & scam)
            End If
            Try
                Process.Start(New ProcessStartInfo(url) With {.UseShellExecute = True})
            Catch ex As Exception
                MessageBox.Show("Could not open the report page: " & ex.Message &
                                vbCrLf & "Address: " & url, "ScamPanic")
            End Try
        End Sub

        Private Sub btnReportGoogle_Click(s As Object, e As EventArgs) Handles btnReportGoogle.Click
            OpenReport(Logic.GoogleReportUrl(SelectedUrl()), "Google Safe Browsing")
        End Sub
        Private Sub btnReportMs_Click(s As Object, e As EventArgs) Handles btnReportMs.Click
            OpenReport(Logic.MicrosoftReportUrl(), "Microsoft scam")
        End Sub
        Private Sub btnReportFtc_Click(s As Object, e As EventArgs) Handles btnReportFtc.Click
            OpenReport(Logic.FtcReportUrl(), "FTC")
        End Sub

        Private Function RunElevated(block As Boolean, domain As String) As Boolean
            Try
                Dim psi As New ProcessStartInfo(Application.ExecutablePath,
                    If(block, "--block ", "--unblock ") & domain) With {
                    .UseShellExecute = True, .Verb = "runas"}
                Dim p = Process.Start(psi)
                p.WaitForExit()
                Return p.ExitCode = 0
            Catch
                Return False ' user declined the admin prompt, etc.
            End Try
        End Function

        Private Sub btnBlock_Click(s As Object, e As EventArgs) Handles btnBlock.Click
            Dim d = Logic.DomainOf(SelectedUrl())
            If d = "" Then
                MessageBox.Show("Pick an address from the list first (run PANIC " &
                                "to capture one).", "ScamPanic")
                Return
            End If
            If MessageBox.Show("Block " & d & " (and www." & d & ") on this computer " &
                               "by adding it to the Windows hosts file?" & vbCrLf &
                               "Windows will ask for administrator permission. " &
                               "Undo is one button, any time.",
                               "ScamPanic", MessageBoxButtons.YesNo) <> DialogResult.Yes Then Return
            If RunElevated(True, d) Then
                lastDomain = d
                Log("Blocked in hosts file: " & d &
                    " (backup: hosts.scampanic-backup)")
                lblStatus.Text = d & " is blocked on this computer. " &
                    "Also check browser notification permissions and remove " &
                    "anything you do not recognize — that is how many of " &
                    "these warnings return."
            Else
                Log("Hosts block did not complete (permission declined?).")
            End If
        End Sub

        Private Sub btnUnblock_Click(s As Object, e As EventArgs) Handles btnUnblock.Click
            Dim d = If(lastDomain <> "", lastDomain, Logic.DomainOf(SelectedUrl()))
            If d = "" Then
                MessageBox.Show("No blocked domain known yet.", "ScamPanic")
                Return
            End If
            If RunElevated(False, d) Then
                Log("Hosts block removed for " & d & ".")
                lblStatus.Text = "Block removed for " & d & "."
            Else
                Log("Undo did not complete (permission declined?).")
            End If
        End Sub

        Private Sub btnShortcut_Click(s As Object, e As EventArgs) Handles btnShortcut.Click
            Try
                Dim desktop = Environment.GetFolderPath(
                    Environment.SpecialFolder.DesktopDirectory)
                ' A real .lnk: Explorer itself watches its hotkey,
                ' so Ctrl+Alt+P launches ScamPanic --panic even if
                ' ScamPanic was not running. (If it is running, its
                ' own hook usually gets there first.)
                Dim shellType = Type.GetTypeFromProgID("WScript.Shell")
                Dim shell = Activator.CreateInstance(shellType)
                Dim link = shellType.InvokeMember("CreateShortcut",
                    Reflection.BindingFlags.InvokeMethod, Nothing, shell,
                    New Object() {Path.Combine(desktop,
                        "PANIC - Scam Warning.lnk")})
                Dim lt = link.GetType()
                Dim setProp = Sub(name As String, value As String)
                                  lt.InvokeMember(name,
                                      Reflection.BindingFlags.SetProperty,
                                      Nothing, link, New Object() {value})
                              End Sub
                setProp("TargetPath", Application.ExecutablePath)
                setProp("Arguments", "--panic")
                setProp("WorkingDirectory", Path.GetDirectoryName(
                    Application.ExecutablePath))
                setProp("Hotkey", "CTRL+ALT+P")
                setProp("Description", "ScamPanic: close the scam page")
                lt.InvokeMember("Save",
                    Reflection.BindingFlags.InvokeMethod, Nothing, link,
                    Nothing)
                lblStatus.Text = "Desktop shortcut created with hotkey " &
                    "Ctrl+Alt+P. Best of all: turn on Start with " &
                    "Windows and tap Esc five times if a warning locks " &
                    "the screen."
                Log("Desktop shortcut created: PANIC - Scam Warning.lnk")
            Catch ex As Exception
                MessageBox.Show("Could not create the shortcut: " & ex.Message,
                                "ScamPanic")
            End Try
        End Sub

        Private Sub btnAbout_Click(s As Object, e As EventArgs) Handles btnAbout.Click
            Dim f As New Form With {.Text = "About ScamPanic", .Width = 640,
                                    .Height = 520}
            Dim t As New TextBox With {.Multiline = True, .ReadOnly = True,
                .Dock = DockStyle.Fill, .ScrollBars = ScrollBars.Vertical,
                .Text = "ScamPanic 1.0 — panic button for fake virus / " &
                        "tech-support scam pages." & vbCrLf & vbCrLf &
                        "By " & Logic.Authors & "." & vbCrLf &
                        Logic.SupportLine & vbCrLf & vbCrLf & Logic.TermsText()}
            f.Controls.Add(t)
            f.ShowDialog(Me)
        End Sub
    End Class
End Namespace
