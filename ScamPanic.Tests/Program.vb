Imports System
Imports System.Collections.Generic
Imports System.Text
Imports ScamPanic

Namespace ScamPanic.Tests
    Module Program
        Dim passed As Integer = 0, failed As Integer = 0
        Sub Check(name As String, cond As Boolean)
            If cond Then passed += 1 Else failed += 1 : Console.WriteLine("FAIL: " & name)
        End Sub
        Sub Main()
            ' URL extraction from binary-ish session data, ASCII + UTF-16
            Dim scam = "https://pc-windows-security-alert.example-scam.com/lock?x=1"
            Dim data = Encoding.ASCII.GetBytes("junk" & ChrW(0) & scam & ChrW(0) &
                                               "https://www.google.com/search")
            Dim urls = Logic.ExtractUrls(data)
            Check("extract ascii scam", urls.Contains(scam))
            Check("extract ascii google", urls.Contains("https://www.google.com/search"))
            Dim data16 = Encoding.Unicode.GetBytes("xx" & ChrW(0) & scam & ChrW(0) & "yy")
            Check("extract utf16", Logic.ExtractUrls(data16).Contains(scam))
            Check("extract empty", Logic.ExtractUrls(New Byte() {}).Count = 0)
            Check("clean trailing punct", Logic.CleanUrl(scam & ").") = scam)
            Check("clean rejects no-dot", Logic.CleanUrl("http://localhost/x") = "")
            Check("clean rejects ftp", Logic.CleanUrl("ftp://example.com/x") = "")
            Check("domain", Logic.DomainOf(scam) = "pc-windows-security-alert.example-scam.com")
            Check("domain bad", Logic.DomainOf("not a url") = "")

            ' ranking: scam candidate before known-good
            Dim ranked = Logic.RankCandidates(New List(Of String) From {
                "https://www.google.com/search?q=weather", scam,
                "https://www.microsoft.com/en-us"})
            Check("rank scam first", ranked(0) = scam)
            Check("known good not candidate",
                  Not Logic.LooksLikeScamCandidate("https://www.google.com/"))
            Check("subdomain known good",
                  Not Logic.LooksLikeScamCandidate("https://mail.google.com/"))
            Check("scam is candidate", Logic.LooksLikeScamCandidate(scam))

            ' report links
            Check("google report", Logic.GoogleReportUrl(scam).Contains("safebrowsing.google.com"))
            Check("ms report", Logic.MicrosoftReportUrl().Contains("microsoft.com"))
            Check("ftc report", Logic.FtcReportUrl().Contains("reportfraud.ftc.gov"))

            ' hosts add / idempotent / blocked / remove / preserve others
            Dim hosts = "127.0.0.1 localhost" & vbCrLf & "# comment" & vbCrLf
            Dim added = Logic.HostsAdd(hosts, "Example-Scam.com")
            Check("hosts add", added.Contains("0.0.0.0 example-scam.com"))
            Check("hosts add www", added.Contains("0.0.0.0 www.example-scam.com"))
            Check("hosts idempotent", Logic.HostsAdd(added, "example-scam.com") = added)
            Check("hosts is blocked", Logic.HostsIsBlocked(added, "example-scam.com"))
            Check("hosts not blocked", Not Logic.HostsIsBlocked(hosts, "example-scam.com"))
            Dim removed = Logic.HostsRemove(added, "example-scam.com")
            Check("hosts remove", Not Logic.HostsIsBlocked(removed, "example-scam.com"))
            Check("hosts preserve localhost", removed.Contains("127.0.0.1 localhost"))
            Check("hosts preserve comment", removed.Contains("# comment"))
            ' a pre-existing manual block is detected, and undo does not
            ' remove lines ScamPanic did not add
            Dim manual = "0.0.0.0 bad.example.com" & vbCrLf
            Check("manual block detected", Logic.HostsIsBlocked(manual, "bad.example.com"))
            Check("undo keeps manual", Logic.HostsRemove(manual, "bad.example.com").Contains("bad.example.com"))
            Check("hosts add empty domain", Logic.HostsAdd(hosts, "") = hosts)
            Check("hosts no trailing newline",
                  Logic.HostsAdd("127.0.0.1 localhost", "x.example.com").Contains("0.0.0.0 x.example.com"))

            ' session paths + safety net
            Dim roots = Logic.ChromiumProfileRoots("C:\Users\B\AppData\Local")
            Check("edge root", roots(0).Contains("Microsoft\Edge"))
            Check("chrome root", roots(1).Contains("Google\Chrome"))
            Check("session path ok", Logic.IsSessionPath(
                "C:\x\Default\Sessions"))
            Check("session file ok", Logic.IsSessionPath(
                "C:\x\Profiles\abc.default\sessionstore.jsonlz4"))
            Check("profile root NOT deletable", Not Logic.IsSessionPath(
                "C:\Users\B\AppData\Local\Google\Chrome\User Data\Default"))
            Check("history NOT deletable", Not Logic.IsSessionPath(
                "C:\x\Default\History"))
            Check("bookmarks NOT deletable", Not Logic.IsSessionPath(
                "C:\x\Default\Bookmarks"))

            ' log + terms
            Dim entry = Logic.LogEntry("2026-12-29 09:00:00", scam, "msedge", True, False)
            Check("log url", entry.Contains(scam))
            Check("log reminder", entry.Contains("never call"))
            Dim terms = Logic.TermsText()
            Check("terms as-is", terms.Contains("as is"))
            Check("terms authors", terms.Contains("Brett Bensley and Mark Bensley"))
            Check("terms support", terms.Contains("@Brett-Bensley-2"))
            Check("terms no exclusion", Not terms.Contains("Cornerstone"))

            ' panic sequences
            Dim d1 As New Logic.PanicSequenceDetector()
            Check("ctrl+alt+p triggers",
                  d1.Feed(Logic.VkP, True, True, False, False, 1000))
            Check("debounce blocks repeat",
                  Not d1.Feed(Logic.VkP, True, True, False, False, 1500))
            Dim d2 As New Logic.PanicSequenceDetector()
            Check("win+shift+p triggers",
                  d2.Feed(Logic.VkP, False, False, True, True, 1000))
            Dim d3 As New Logic.PanicSequenceDetector()
            Check("plain p no trigger",
                  Not d3.Feed(Logic.VkP, False, False, False, False, 1000))
            Dim d4 As New Logic.PanicSequenceDetector()
            Dim escHit = False
            For i = 0 To 4
                escHit = d4.Feed(Logic.VkEscape, False, False, False,
                                 False, 1000 + i * 300)
            Next
            Check("esc x5 triggers", escHit)
            Dim d5 As New Logic.PanicSequenceDetector()
            Dim escSlow = False
            For i = 0 To 4
                escSlow = d5.Feed(Logic.VkEscape, False, False, False,
                                  False, 1000 + i * 1500)
            Next
            Check("slow esc no trigger", Not escSlow)
            Dim d6 As New Logic.PanicSequenceDetector()
            Dim f9Hit = False
            For i = 0 To 2
                f9Hit = d6.Feed(Logic.VkF9, False, False, False,
                                False, 1000 + i * 400)
            Next
            Check("f9 x3 triggers", f9Hit)
            Check("trigger help honest about SAS",
                  Logic.TriggerHelpText().Contains("Ctrl+Alt+Delete"))

            ' watchdog scoring
            Check("fullscreen scam title triggers", Logic.IsScamWindow(
                "Microsoft Windows Security Center - Virus Alert",
                "msedge", True))
            Check("windowed scam title no auto-prompt", Not Logic.IsScamWindow(
                "Microsoft Windows Security Center - Virus Alert",
                "msedge", False))
            Check("fullscreen video no trigger", Not Logic.IsScamWindow(
                "Funny cats - YouTube", "chrome", True))
            Check("non-browser never triggers", Not Logic.IsScamWindow(
                "Windows Security Virus Trojan", "notepad", True))
            Check("phone in title scores", Logic.IsScamWindow(
                "Call us directly 1-888-735-8064", "chrome", True))


            ' Ctrl+Alt+Esc triggers; Ctrl+Shift+Esc must NOT (Windows
            ' opens Task Manager with it; PATH route takes over)
            Dim d7 As New Logic.PanicSequenceDetector()
            Check("ctrl+alt+esc triggers",
                  d7.Feed(Logic.VkEscape, True, True, False, False, 1000))
            Dim d8 As New Logic.PanicSequenceDetector()
            Check("ctrl+shift+esc left for Task Manager",
                  Not d8.Feed(Logic.VkEscape, True, False, True, False, 1000))
            Check("task manager help exact command",
                  Logic.TaskManagerHelpText().Contains("scampanic --panic"))
            Check("trigger help names PATH route",
                  Logic.TriggerHelpText().Contains("Run new task"))

            ' user PATH add/remove/contains
            Dim folder = "C:\Tools\ScamPanic"
            Check("path add to empty", Logic.PathAdd("", folder) = folder)
            Check("path add appends",
                  Logic.PathAdd("C:\Windows;C:\Windows\System32", folder) =
                  "C:\Windows;C:\Windows\System32;" & folder)
            Check("path add trailing semicolon",
                  Logic.PathAdd("C:\Windows;", folder) = "C:\Windows;" & folder)
            Check("path add idempotent",
                  Logic.PathAdd("C:\Windows;" & folder, folder) =
                  "C:\Windows;" & folder)
            Check("path contains case/trailing slash",
                  Logic.PathContains("c:\tools\scampanic\;C:\Windows", folder))
            Check("path contains quoted entry",
                  Logic.PathContains(ChrW(34) & folder & ChrW(34), folder))
            Check("path not contains substring",
                  Not Logic.PathContains("C:\Tools\ScamPanicExtra", folder))
            Check("path remove preserves others",
                  Logic.PathRemove("C:\Windows;" & folder & ";%USERPROFILE%\bin",
                                   folder) = "C:\Windows;%USERPROFILE%\bin")
            Check("path remove only entry",
                  Logic.PathRemove(folder, folder) = "")
            Check("path remove absent unchanged",
                  Logic.PathRemove("C:\Windows", folder) = "C:\Windows")
            Check("path add empty folder no-op",
                  Logic.PathAdd("C:\Windows", "") = "C:\Windows")

            Console.WriteLine(passed & " passed, " & failed & " failed")
            Environment.Exit(If(failed = 0, 0, 1))
        End Sub
    End Module
End Namespace
