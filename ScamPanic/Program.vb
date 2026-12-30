Imports System
Imports System.IO
Imports System.Windows.Forms

Namespace ScamPanic
    Public Module Program
        <STAThread>
        Public Sub Main(args As String())
            ' Elevated helper mode: the main window relaunches this exe
            ' as administrator to edit the hosts file, then exits.
            If args.Length >= 2 AndAlso (args(0) = "--block" OrElse args(0) = "--unblock") Then
                Environment.Exit(HostsHelper(args(0) = "--block", args(1)))
                Return
            End If
            Application.EnableVisualStyles()
            Application.SetCompatibleTextRenderingDefault(False)
            ' --panic: launched from the Desktop shortcut (whose
            ' Explorer hotkey Ctrl+Alt+P works even when ScamPanic
            ' was not running); go straight to the panic prompt.
            Dim panicNow = args.Length >= 1 AndAlso args(0) = "--panic"
            Application.Run(New FMain(panicNow))
        End Sub

        Public Function HostsPath() As String
            Return Path.Combine(Environment.GetFolderPath(
                Environment.SpecialFolder.System), "drivers\etc\hosts")
        End Function

        Public Function HostsHelper(block As Boolean, domain As String) As Integer
            Try
                Dim p = HostsPath()
                Dim text = If(File.Exists(p), File.ReadAllText(p), "")
                Dim updated = If(block, Logic.HostsAdd(text, domain),
                                        Logic.HostsRemove(text, domain))
                If updated <> text Then
                    ' One backup, first time only, beside the hosts file.
                    Dim bak = p & ".scampanic-backup"
                    If Not File.Exists(bak) AndAlso File.Exists(p) Then
                        File.Copy(p, bak)
                    End If
                    File.WriteAllText(p, updated)
                End If
                Return 0
            Catch
                Return 1
            End Try
        End Function
    End Module
End Namespace
