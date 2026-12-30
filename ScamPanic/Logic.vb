Imports System
Imports System.Collections.Generic
Imports System.Text
Imports System.Text.RegularExpressions

Namespace ScamPanic

    ' Pure logic, no WinForms: URL extraction, hosts-file editing,
    ' session-file locations, report links, incident log text.
    ' The headless tests link this exact file.
    Public Module Logic

        Public Const AppName As String = "ScamPanic"
        Public Const Authors As String = "Brett Bensley and Mark Bensley"
        Public Const SupportLine As String =
            "Support our efforts: Venmo @Brett-Bensley-2, or PayPal " &
            "https://www.paypal.me/BrettBensley or bdbensley@gmail.com."
        Public Const HostsMarker As String = "# ScamPanic block"

        Public ReadOnly BrowserProcesses As String() =
            {"msedge", "chrome", "firefox", "brave", "opera", "vivaldi"}

        ' ---------- URLs ----------

        Private ReadOnly UrlRegex As New Regex(
            "https?://[A-Za-z0-9\-\._~:/?#\[\]@!$&'()*+,;=%]+",
            RegexOptions.IgnoreCase)

        ' Pull every plausible URL out of raw bytes (session files are
        ' binary; URLs sit in them as plain or UTF-16 text). Trailing
        ' punctuation from surrounding data is trimmed.
        Public Function ExtractUrls(data As Byte()) As List(Of String)
            Dim found As New List(Of String)()
            If data Is Nothing OrElse data.Length = 0 Then Return found
            Dim seen As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            For Each enc In {Encoding.ASCII, Encoding.Unicode}
                Dim text = enc.GetString(data)
                For Each m As Match In UrlRegex.Matches(text)
                    Dim u = CleanUrl(m.Value)
                    If u <> "" AndAlso seen.Add(u) Then found.Add(u)
                Next
            Next
            Return found
        End Function

        Public Function CleanUrl(raw As String) As String
            If raw Is Nothing Then Return ""
            Dim u = raw.Trim()
            While u.Length > 0 AndAlso ".,;:!?""'<>)\]}|".Contains(u(u.Length - 1).ToString())
                u = u.Substring(0, u.Length - 1)
            End While
            Dim uri As Uri = Nothing
            If Not Uri.TryCreate(u, UriKind.Absolute, uri) Then Return ""
            If uri.Scheme <> "http" AndAlso uri.Scheme <> "https" Then Return ""
            If uri.Host = "" OrElse Not uri.Host.Contains(".") Then Return ""
            Return u
        End Function

        Public Function DomainOf(url As String) As String
            Dim uri As Uri = Nothing
            If Not Uri.TryCreate(If(url, ""), UriKind.Absolute, uri) Then Return ""
            Return uri.Host.ToLowerInvariant()
        End Function

        ' Domains that are plainly not the scam page: browser internals,
        ' search engines, and the big legitimate sites a session file
        ' will also mention. The user still picks from the full list.
        Private ReadOnly KnownGood As String() = {
            "google.com", "www.google.com", "bing.com", "www.bing.com",
            "microsoft.com", "www.microsoft.com", "live.com", "office.com",
            "mozilla.org", "www.mozilla.org", "apple.com", "youtube.com",
            "www.youtube.com", "facebook.com", "www.facebook.com",
            "wikipedia.org", "en.wikipedia.org", "amazon.com",
            "www.amazon.com", "gstatic.com", "googleapis.com",
            "msn.com", "www.msn.com", "outlook.com", "yahoo.com"}

        Public Function LooksLikeScamCandidate(url As String) As Boolean
            Dim d = DomainOf(url)
            If d = "" Then Return False
            For Each g In KnownGood
                If d = g OrElse d.EndsWith("." & g) Then Return False
            Next
            Return True
        End Function

        ' Rank candidates: scam-looking first, longest path next
        ' (scam pages carry long random paths), keep input order stable.
        Public Function RankCandidates(urls As List(Of String)) As List(Of String)
            Dim scored As New List(Of Tuple(Of Integer, Integer, String))()
            For i = 0 To urls.Count - 1
                Dim score = If(LooksLikeScamCandidate(urls(i)), 0, 100000) - urls(i).Length
                scored.Add(Tuple.Create(score, i, urls(i)))
            Next
            scored.Sort(Function(a, b)
                            If a.Item1 <> b.Item1 Then Return a.Item1.CompareTo(b.Item1)
                            Return a.Item2.CompareTo(b.Item2)
                        End Function)
            Dim out As New List(Of String)()
            For Each s In scored : out.Add(s.Item3) : Next
            Return out
        End Function

        ' ---------- report links ----------

        Public Function GoogleReportUrl(url As String) As String
            ' Safe Browsing report; the form asks for the URL, so we
            ' also copy it to the clipboard in the GUI.
            Return "https://safebrowsing.google.com/safebrowsing/report_phish/"
        End Function

        Public Function MicrosoftReportUrl() As String
            Return "https://www.microsoft.com/en-us/concern/scam"
        End Function

        Public Function FtcReportUrl() As String
            Return "https://reportfraud.ftc.gov/"
        End Function

        Public Function Ic3ReportUrl() As String
            Return "https://www.ic3.gov/"
        End Function

        ' ---------- hosts file ----------

        ' Add a block for domain (and www.) unless already present.
        ' Returns the new file text; unchanged text if already blocked.
        Public Function HostsAdd(text As String, domain As String) As String
            Dim d = domain.Trim().ToLowerInvariant()
            If d = "" Then Return text
            If HostsIsBlocked(text, d) Then Return text
            Dim sb As New StringBuilder(text)
            If sb.Length > 0 AndAlso Not text.EndsWith(vbLf) Then sb.AppendLine()
            sb.AppendLine("0.0.0.0 " & d & " " & HostsMarker)
            If Not d.StartsWith("www.") Then
                sb.AppendLine("0.0.0.0 www." & d & " " & HostsMarker)
            End If
            Return sb.ToString()
        End Function

        ' Remove only lines ScamPanic added for this domain.
        Public Function HostsRemove(text As String, domain As String) As String
            Dim d = domain.Trim().ToLowerInvariant()
            Dim keep As New List(Of String)()
            For Each line In SplitLines(text)
                Dim t = line.Trim()
                Dim ours = t.Contains(HostsMarker) AndAlso
                    (t.Contains(" " & d & " ") OrElse t.Contains(" www." & d & " ") OrElse
                     t.EndsWith(" " & d) OrElse t.EndsWith(" www." & d))
                If Not ours Then keep.Add(line)
            Next
            Return String.Join(vbCrLf, keep)
        End Function

        Public Function HostsIsBlocked(text As String, domain As String) As Boolean
            Dim d = domain.Trim().ToLowerInvariant()
            For Each line In SplitLines(text)
                Dim t = line.Trim().ToLowerInvariant()
                If t.StartsWith("#") Then Continue For
                Dim parts = t.Split(New Char() {" "c, ChrW(9)},
                                    StringSplitOptions.RemoveEmptyEntries)
                If parts.Length >= 2 AndAlso
                   (parts(0) = "0.0.0.0" OrElse parts(0) = "127.0.0.1") Then
                    For i = 1 To parts.Length - 1
                        If parts(i) = d Then Return True
                    Next
                End If
            Next
            Return False
        End Function

        Public Function SplitLines(text As String) As String()
            If text Is Nothing Then Return New String() {}
            Return text.Replace(vbCrLf, vbLf).Replace(vbCr, vbLf).Split(ChrW(10))
        End Function

        ' ---------- browser session files ----------
        ' Relative paths under the profile roots. Deleting ONLY these
        ' removes "restore pages" without touching history, bookmarks,
        ' passwords, or cookies.

        Public Function ChromiumSessionRelPaths() As String()
            Return {
                "Sessions",                 ' folder, Chrome/Edge 95+
                "Current Session", "Current Tabs",
                "Last Session", "Last Tabs"}
        End Function

        Public Function ChromiumProfileRoots(localAppData As String) As String()
            Return {
                IO.Path.Combine(localAppData, "Microsoft\Edge\User Data\Default"),
                IO.Path.Combine(localAppData, "Google\Chrome\User Data\Default"),
                IO.Path.Combine(localAppData, "BraveSoftware\Brave-Browser\User Data\Default"),
                IO.Path.Combine(localAppData, "Vivaldi\User Data\Default")}
        End Function

        Public Function FirefoxSessionRelPaths() As String()
            Return {
                "sessionstore.jsonlz4",
                "sessionstore-backups"}     ' folder
        End Function

        ' True if a path is one we are allowed to delete: its final
        ' component must be a known session name. Safety net so a bug
        ' can never wipe a whole profile.
        Public Function IsSessionPath(path As String) As Boolean
            Dim norm = path.Replace("\"c, "/"c).TrimEnd("/"c)
            Dim name = norm.Substring(norm.LastIndexOf("/"c) + 1)
            For Each n In ChromiumSessionRelPaths()
                If String.Equals(name, n, StringComparison.OrdinalIgnoreCase) Then Return True
            Next
            For Each n In FirefoxSessionRelPaths()
                If String.Equals(name, n, StringComparison.OrdinalIgnoreCase) Then Return True
            Next
            Return False
        End Function

        ' ---------- incident log ----------

        Public Function LogEntry(whenText As String, url As String,
                                 browsersKilled As String,
                                 sessionCleared As Boolean,
                                 hostsBlocked As Boolean) As String
            Dim sb As New StringBuilder()
            sb.AppendLine("---- ScamPanic incident " & whenText & " ----")
            sb.AppendLine("Scam URL: " & If(url = "", "(not captured)", url))
            sb.AppendLine("Domain: " & If(DomainOf(url) = "", "(unknown)", DomainOf(url)))
            sb.AppendLine("Browsers closed: " & If(browsersKilled = "", "none found running", browsersKilled))
            sb.AppendLine("Restore-session cleared: " & If(sessionCleared, "yes", "no"))
            sb.AppendLine("Blocked in hosts file: " & If(hostsBlocked, "yes", "no"))
            sb.AppendLine("Reminder: never call a phone number shown by a web page warning.")
            Return sb.ToString()
        End Function

        ' ---------- panic triggers ----------
        ' A registered hotkey alone can be swallowed when a scam page
        ' holds fullscreen + Keyboard Lock, so ScamPanic also watches
        ' a low-level keyboard hook for panic sequences a frightened
        ' user can manage, and a watchdog for the scam window itself.
        ' Ctrl+Alt+Delete can NEVER be intercepted: it is Windows'
        ' secure attention sequence, handled by Winlogon before any
        ' hook or hotkey sees it. That is by design.

        Public Const VkEscape As Integer = &H1B
        Public Const VkP As Integer = &H50
        Public Const VkF9 As Integer = &H78

        Public Function TriggerHelpText() As String
            Return "If a fake warning locks the screen: tap Esc five " &
                   "times fast, or press Ctrl+Alt+P, Ctrl+Alt+Esc, " &
                   "or Win+Shift+P, or tap F9 three times. If none " &
                   "of those reach ScamPanic, use the Task Manager " &
                   "route: Ctrl+Shift+Esc opens Task Manager (or " &
                   "Ctrl+Alt+Delete, then Task Manager), click " &
                   """Run new task"", type scampanic --panic and " &
                   "press Enter. That needs the one-time ""Add to " &
                   "PATH"" setup below, done before trouble. " &
                   "Ctrl+Alt+Delete always works (Windows reserves " &
                   "it; no program can intercept it)."
        End Function

        Public Function TaskManagerHelpText() As String
            Return "TASK MANAGER ROUTE (set up once, before trouble): " &
                   "click ""Add ScamPanic to PATH"" in ScamPanic. " &
                   "No administrator permission is needed; it adds " &
                   "this program's folder to your own user PATH. " &
                   "Then, when a fake warning locks the screen: " &
                   "(1) press Ctrl+Shift+Esc for Task Manager, or " &
                   "Ctrl+Alt+Delete and choose Task Manager; " &
                   "(2) click ""Run new task"" (Windows 11; on " &
                   "Windows 10: File > Run new task); (3) type " &
                   "scampanic --panic and press Enter. ScamPanic " &
                   "opens straight to the panic prompt. Plain " &
                   "scampanic (without --panic) just opens the " &
                   "window. Note: programs already running keep " &
                   "the old PATH, so test it once after setup; if " &
                   "Task Manager says it cannot find scampanic, " &
                   "sign out and back in, or restart, once."
        End Function

        ' ---------- user PATH (Task Manager route) ----------
        ' Adding ScamPanic's folder to the per-user PATH (registry
        ' HKCU\Environment, no administrator rights) lets Task
        ' Manager's "Run new task" launch it by name alone:
        ' scampanic --panic. These are pure string functions so
        ' the tests can prove add/remove never mangles other
        ' entries. Comparison ignores case, surrounding quotes,
        ' and a trailing backslash.

        Public Function NormalizePathEntry(entry As String) As String
            Dim e = If(entry, "").Trim().Trim(""""c).Trim()
            While e.Length > 3 AndAlso (e.EndsWith("\") OrElse e.EndsWith("/"))
                e = e.Substring(0, e.Length - 1)
            End While
            Return e.ToLowerInvariant()
        End Function

        Public Function PathContains(pathValue As String,
                                     folder As String) As Boolean
            Dim want = NormalizePathEntry(folder)
            If want = "" Then Return False
            For Each entry In If(pathValue, "").Split(";"c)
                If NormalizePathEntry(entry) = want Then Return True
            Next
            Return False
        End Function

        ' Append folder unless already present (any spelling).
        ' Existing entries are preserved exactly and in order.
        Public Function PathAdd(pathValue As String,
                                folder As String) As String
            Dim f = If(folder, "").Trim().Trim(""""c).Trim()
            If f = "" Then Return If(pathValue, "")
            If PathContains(pathValue, f) Then Return If(pathValue, "")
            Dim cur = If(pathValue, "").TrimEnd()
            If cur = "" Then Return f
            If cur.EndsWith(";") Then Return cur & f
            Return cur & ";" & f
        End Function

        ' Remove every entry matching folder; other entries keep
        ' their exact spelling and order. Empty entries dropped.
        Public Function PathRemove(pathValue As String,
                                   folder As String) As String
            Dim want = NormalizePathEntry(folder)
            Dim keep As New List(Of String)()
            For Each entry In If(pathValue, "").Split(";"c)
                If entry.Trim() = "" Then Continue For
                If NormalizePathEntry(entry) = want Then Continue For
                keep.Add(entry)
            Next
            Return String.Join(";", keep)
        End Function

        ' Stateful, pure, testable sequence detector. Feed every
        ' key-down with modifier state and a millisecond clock;
        ' returns True once when a panic sequence completes.
        Public Class PanicSequenceDetector
            Private escTimes As New List(Of Long)()
            Private f9Times As New List(Of Long)()
            Private lastTriggerMs As Long = -100000

            Public Function Feed(vk As Integer, ctrl As Boolean,
                                 alt As Boolean, shift As Boolean,
                                 win As Boolean, nowMs As Long) As Boolean
                If nowMs - lastTriggerMs < 3000 Then Return False ' debounce
                Dim hit = False
                If vk = VkP AndAlso ((ctrl AndAlso alt) OrElse (win AndAlso shift)) Then
                    hit = True
                ElseIf vk = VkEscape AndAlso ctrl AndAlso alt Then
                    ' Ctrl+Alt+Esc: Brett's Task-Manager-adjacent
                    ' combo. Unlike Ctrl+Alt+Delete this is not
                    ' reserved, so the hook can catch it and panic
                    ' directly. (Ctrl+Shift+Esc is deliberately NOT
                    ' intercepted: Windows opens Task Manager with
                    ' it, and from there "scampanic --panic" works
                    ' via the PATH route.)
                    hit = True
                ElseIf vk = VkEscape AndAlso Not ctrl AndAlso Not alt Then
                    escTimes.Add(nowMs)
                    escTimes.RemoveAll(Function(t) nowMs - t > 3000)
                    hit = escTimes.Count >= 5
                    If hit Then escTimes.Clear()
                ElseIf vk = VkF9 Then
                    f9Times.Add(nowMs)
                    f9Times.RemoveAll(Function(t) nowMs - t > 2000)
                    hit = f9Times.Count >= 3
                    If hit Then f9Times.Clear()
                End If
                If hit Then lastTriggerMs = nowMs
                Return hit
            End Function
        End Class

        ' ---------- scam-window watchdog scoring ----------
        ' The watchdog polls the foreground window. A browser window
        ' covering the whole screen whose title sounds like a fake
        ' warning is almost certainly the scam, even if every key
        ' was swallowed. Score >= 5 triggers the panic prompt.
        Private ReadOnly ScamPhrases As String() = {
            "windows security", "microsoft support", "virus", "trojan",
            "spyware", "infected", "security alert", "call now",
            "call us", "helpline", "your pc", "your computer",
            "firewall alert", "error code", "do not shut down",
            "do not restart", "1-888", "1-800", "1-855", "1-877"}

        Public Function ScamWindowScore(title As String,
                                        processName As String,
                                        isFullscreen As Boolean) As Integer
            Dim score = 0
            Dim proc = If(processName, "").ToLowerInvariant()
            Dim isBrowser = Array.IndexOf(BrowserProcesses, proc) >= 0
            If Not isBrowser Then Return 0
            If isFullscreen Then score += 2
            Dim t = If(title, "").ToLowerInvariant()
            Dim hits = 0
            For Each phrase In ScamPhrases
                If t.Contains(phrase) Then hits += 1
            Next
            score += Math.Min(hits, 3) * 2
            Return score
        End Function

        Public Function IsScamWindow(title As String,
                                     processName As String,
                                     isFullscreen As Boolean) As Boolean
            Return ScamWindowScore(title, processName, isFullscreen) >= 5
        End Function

        Public Function TermsText() As String
            Return "TERMS OF USE, DISCLAIMER, AND LIMITATION OF LIABILITY" & vbCrLf & vbCrLf &
"1. Acceptance. By installing, copying, or using ScamPanic you accept these terms." & vbCrLf &
"2. As is. ScamPanic is provided ""as is"" and ""as available"", without warranty of any kind, express or implied. No promise is made that it is error-free, that it will capture every scam address, block every scam site, or remove every trace of a scam page." & vbCrLf &
"3. What it does. ScamPanic closes web browsers, deletes browser restore-session files so pages do not reopen, and can add a domain to the Windows hosts file. Closing a browser can lose unsaved work in web pages. You are responsible for deciding when to use it." & vbCrLf &
"4. Verify. Check the captured address before reporting or blocking; session files can contain other addresses. Reporting a site does not guarantee it will be taken down." & vbCrLf &
"5. Backups and data. Keep backups of anything important. The authors are not responsible for lost or corrupted data, however caused." & vbCrLf &
"6. Security. ScamPanic is not antivirus software and does not clean an infected computer. If you called a scam number, gave remote access, or entered payment or password details, contact your bank, change passwords from a clean device, and get the computer checked." & vbCrLf &
"7. Lawful use. Use ScamPanic only on computers you own or are authorized to service, and only to block sites you believe are fraudulent." & vbCrLf &
"8. No professional advice. Nothing in ScamPanic is legal, financial, or security advice for your specific situation." & vbCrLf &
"9. Liability. To the fullest extent permitted by law, the authors are not liable for any damages arising from use of ScamPanic, including lost data, lost profits, or losses to scammers. Total liability is capped at the amount you paid for the program, which may be nothing. Some jurisdictions do not allow these limits, so they may not fully apply to you." & vbCrLf &
"10. Support and law. Support and updates are a courtesy only; contributions create no warranty or contract. These terms are not legal advice; consult your own attorney for advice about your situation." & vbCrLf & vbCrLf &
"By " & Authors & ". " & SupportLine
        End Function

    End Module
End Namespace
