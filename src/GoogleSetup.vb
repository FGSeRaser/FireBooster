' Fire Booster – von FGSeRaser (https://github.com/FGSeRaser)
' Google Play Store + Google-Dienste auf Fire-Tablets installieren.
Imports System.Diagnostics
Imports System.IO
Imports System.IO.Compression
Imports System.Text.RegularExpressions

Partial Public Class MainForm

    Private Const AppFileFilter As String = "Android-Apps (*.apk;*.apkm;*.apks;*.xapk)|*.apk;*.apkm;*.apks;*.xapk"

    Private Class GappsPart
        Public Property Key As String
        Public Property Title As String
        Public Property Package As String
        Public Property IsOptional As Boolean
        Public Property FilePath As String = ""
        ' UI
        Public Property LblState As Label
        Public Property LblWant As Label
        Public Property LblFile As Label
        Public Property DownloadUrl As String = ""
    End Class

    Private ReadOnly gappsParts As New List(Of GappsPart) From {
        New GappsPart With {.Key = "acc", .Title = "1.  Google Account Manager", .Package = "com.google.android.gsf.login", .IsOptional = True},
        New GappsPart With {.Key = "gsf", .Title = "2.  Google Services Framework", .Package = "com.google.android.gsf"},
        New GappsPart With {.Key = "gms", .Title = "3.  Google Play-Dienste", .Package = "com.google.android.gms"},
        New GappsPart With {.Key = "store", .Title = "4.  Google Play Store", .Package = "com.android.vending"}
    }

    Private Shared ReadOnly Property GappsDir As String
        Get
            Return Path.Combine(Journal.DataDir, "Gapps")
        End Get
    End Property

    Private lblGoogleSummary As Label

#Region "Seite"

    Private Function BuildGooglePage() As Control
        Dim stack As TableLayoutPanel = Nothing
        Dim page = ScrollPage(stack)

        Dim intro = Card("Google Play Store installieren",
                         "Fire Booster installiert die vier Google-Teile in der richtigen Reihenfolge, gibt den Google-Diensten die nötigen Rechte und nimmt sie aus der Akku-Optimierung (sonst kommen auf Fire OS 8 keine Benachrichtigungen). Kein Root nötig.")
        lblGoogleSummary = Theme.MakeLabel("Status: –", 11, True, Theme.Muted)
        intro.Controls.Add(lblGoogleSummary)
        stack.Controls.Add(intro)

        Dim files = Card("Schritt 1: Passende Dateien holen",
                         "Google erlaubt nicht, dass Programme die Dateien mitliefern. Lade sie einmal bei APKMirror (Knopf 'Download-Seite') und lege sie in den Gapps-Ordner – Fire Booster erkennt sie automatisch. Welche Version passt, steht unter jedem Teil (hängt von deinem Fire OS ab).")
        Dim frow = Theme.ButtonRow()
        Dim bOpen = Theme.MakeButton("Gapps-Ordner öffnen")
        AddHandler bOpen.Click, Sub(s, e)
                                    Directory.CreateDirectory(GappsDir)
                                    OpenUrl(GappsDir)
                                End Sub
        Dim bScan = Theme.MakeButton("Ordner neu einlesen")
        AddHandler bScan.Click, Sub(s, e) ScanGappsFolder(True)
        frow.Controls.Add(bOpen)
        frow.Controls.Add(bScan)
        files.Controls.Add(frow)

        For Each part In gappsParts
            Dim p = part
            Dim title = Theme.MakeLabel(p.Title & If(p.IsOptional, "  (ab Fire OS 8 optional)", ""), 11, True)
            title.Margin = New Padding(0, 16, 0, 0)
            files.Controls.Add(title)
            p.LblState = Theme.MakeLabel("Auf dem Tablet: –", 9.5F, False, Theme.Muted)
            files.Controls.Add(p.LblState)
            p.LblWant = WrapLabel("Passende Version: Tablet verbinden", Theme.Fg, 9.5F)
            files.Controls.Add(p.LblWant)
            p.LblFile = WrapLabel("Datei: noch keine", Theme.Warn, 9.5F)
            files.Controls.Add(p.LblFile)
            Dim row = Theme.ButtonRow()
            Dim bDl = Theme.MakeButton("Download-Seite")
            AddHandler bDl.Click, Sub(s, e) OpenUrl(If(p.DownloadUrl <> "", p.DownloadUrl, "https://www.apkmirror.com/"))
            Dim bPick = Theme.MakeButton("Datei wählen …")
            AddHandler bPick.Click, Sub(s, e)
                                        Using dlg As New OpenFileDialog With {.Filter = AppFileFilter, .Title = p.Title.Substring(4)}
                                            If dlg.ShowDialog(Me) = DialogResult.OK Then
                                                p.FilePath = dlg.FileName
                                                UpdateGappsFileLabels()
                                            End If
                                        End Using
                                    End Sub
            row.Controls.Add(bDl)
            row.Controls.Add(bPick)
            files.Controls.Add(row)
        Next
        stack.Controls.Add(files)

        Dim inst = Card("Schritt 2: Installieren",
                        "Danach das Tablet neu starten und 5–10 Minuten im WLAN warten, bevor du dich im Play Store anmeldest – die Google-Dienste aktualisieren sich in der Zeit selbst.")
        Dim irow = Theme.ButtonRow()
        Dim bInst = Theme.MakeButton("Google Play installieren", True)
        AddHandler bInst.Click, Async Sub(s, e) Await InstallGoogleAsync()
        Dim bReboot = Theme.MakeButton("Tablet neu starten")
        AddHandler bReboot.Click, Async Sub(s, e)
                                      If Not RequireDevice() Then Return
                                      Await RunBusy("Starte neu …", Async Function()
                                                                       Await adb.RunAsync("reboot", 20000)
                                                                       Log("Tablet startet neu.")
                                                                   End Function)
                                  End Sub
        irow.Controls.Add(bInst)
        irow.Controls.Add(bReboot)
        inst.Controls.Add(irow)
        stack.Controls.Add(inst)

        Dim fix = Card("Probleme lösen",
                       "Play Store stürzt ab oder lädt nichts? 'Reparieren' leert die Daten von Play Store und Play-Diensten (Google-Konto evtl. neu anmelden). 'Entfernen' löscht alle vier Google-Teile wieder vom Tablet.")
        Dim xrow = Theme.ButtonRow()
        Dim bFix = Theme.MakeButton("Reparieren")
        AddHandler bFix.Click, Async Sub(s, e) Await RepairGoogleAsync()
        Dim bDel = Theme.MakeButton("Google-Dienste entfernen")
        AddHandler bDel.Click, Async Sub(s, e) Await RemoveGoogleAsync()
        xrow.Controls.Add(bFix)
        xrow.Controls.Add(bDel)
        fix.Controls.Add(xrow)
        fix.Controls.Add(WrapLabel("Hinweis: Auf Fire OS 8 melden einzelne Apps (z. B. YouTube Kids, Gboard) manchmal fälschlich, dass Play-Dienste fehlen. Das liegt an Fire OS, nicht an der Installation.", Theme.Muted, 9))
        stack.Controls.Add(fix)

        Directory.CreateDirectory(GappsDir)
        UpdateGappsAdvice()
        Return page
    End Function

#End Region

#Region "Empfehlung & Dateien"

    ''' <summary>Passende Versionen je nach Fire OS (Android-Version) und Prozessor-Architektur.</summary>
    Private Sub UpdateGappsAdvice()
        Dim sdk = If(currentDevice IsNot Nothing, currentDevice.Sdk, 0)
        Dim abi = If(currentDevice IsNot Nothing AndAlso currentDevice.Abi <> "", currentDevice.Abi, "")
        Dim abiText = If(abi = "", "passend zu deinem Tablet", If(abi.StartsWith("arm64"), "arm64-v8a", "armeabi-v7a"))

        Dim acc = gappsParts(0), gsf = gappsParts(1), gms = gappsParts(2), store = gappsParts(3)
        Const Mirror As String = "https://www.apkmirror.com/apk/google-inc/"

        If sdk = 0 Then
            For Each p In gappsParts
                p.LblWant.Text = "Passende Version: zuerst Tablet verbinden"
            Next
            acc.DownloadUrl = Mirror & "google-account-manager/"
            gsf.DownloadUrl = Mirror & "google-services-framework/"
        ElseIf sdk >= 30 Then
            acc.LblWant.Text = "Passende Version: 7.1.2"
            acc.DownloadUrl = Mirror & "google-account-manager/google-account-manager-7-1-2-release/"
            gsf.LblWant.Text = "Passende Version: 10-6494331 (Android 10) – KEINE Version 11 oder höher, die lässt sich nicht installieren"
            gsf.DownloadUrl = Mirror & "google-services-framework/google-services-framework-10-6494331-release/"
            gms.LblWant.Text = $"Passende Version: neueste Version für Android 11+ (minAPI30), {abiText}, nodpi"
        ElseIf sdk >= 28 Then
            acc.LblWant.Text = "Passende Version: 7.1.2"
            acc.DownloadUrl = Mirror & "google-account-manager/google-account-manager-7-1-2-release/"
            gsf.LblWant.Text = "Passende Version: 9-4832352 (Android 9) – KEINE Version 10 oder höher"
            gsf.DownloadUrl = Mirror & "google-services-framework/google-services-framework-9-4832352-release/"
            gms.LblWant.Text = $"Passende Version: neueste Version für Android 9+ (minAPI28), {abiText}, nodpi"
        ElseIf sdk >= 25 Then
            acc.LblWant.Text = "Passende Version: 7.1.2"
            acc.DownloadUrl = Mirror & "google-account-manager/google-account-manager-7-1-2-release/"
            gsf.LblWant.Text = "Passende Version: 7.1.2"
            gsf.DownloadUrl = Mirror & "google-services-framework/google-services-framework-7-1-2-release/"
            gms.LblWant.Text = $"Passende Version: letzte Version für Android 7.1 (minAPI25), {abiText}, nodpi"
        Else
            acc.LblWant.Text = "Passende Version: 5.1-1743759"
            acc.DownloadUrl = Mirror & "google-account-manager/google-account-manager-5-1-1743759-release/"
            gsf.LblWant.Text = "Passende Version: 5.1-1743759"
            gsf.DownloadUrl = Mirror & "google-services-framework/google-services-framework-5-1-1743759-release/"
            gms.LblWant.Text = $"Passende Version: letzte Version für Android 5 (minAPI21), {abiText}, nodpi"
        End If
        If sdk > 0 Then store.LblWant.Text = "Passende Version: neueste Version (Variante 'nodpi')"
        gms.DownloadUrl = Mirror & "google-play-services/"
        store.DownloadUrl = Mirror & "google-play-store/"
        UpdateGappsFileLabels()
    End Sub

    ''' <summary>Ordnet Dateien im Gapps-Ordner anhand ihres Namens den vier Teilen zu.</summary>
    Private Sub ScanGappsFolder(verbose As Boolean)
        Directory.CreateDirectory(GappsDir)
        Dim found = 0
        Dim exts = {".apk", ".apkm", ".apks", ".xapk"}
        For Each f In Directory.GetFiles(GappsDir).OrderByDescending(Function(x) File.GetLastWriteTime(x))
            If Not exts.Contains(Path.GetExtension(f).ToLowerInvariant()) Then Continue For
            Dim key = GuessGappsPart(Path.GetFileName(f))
            If key Is Nothing Then Continue For
            Dim p = gappsParts.First(Function(x) x.Key = key)
            ' Neueste Datei gewinnt, manuell gewählte Datei bleibt
            If p.FilePath = "" OrElse Not File.Exists(p.FilePath) Then
                p.FilePath = f
                found += 1
            End If
        Next
        UpdateGappsFileLabels()
        If verbose Then Log($"Gapps-Ordner eingelesen: {gappsParts.Where(Function(p) p.FilePath <> "").Count()} von 4 Dateien zugeordnet.")
    End Sub

    Private Shared Function GuessGappsPart(fileName As String) As String
        Dim n = fileName.ToLowerInvariant().Replace("_", " ").Replace("-", " ")
        If n.Contains("gsf.login") OrElse n.Contains("account manager") Then Return "acc"
        If n.Contains("com.google.android.gsf") OrElse n.Contains("services framework") Then Return "gsf"
        If n.Contains("com.google.android.gms") OrElse n.Contains("play services") OrElse n.Contains("play dienste") Then Return "gms"
        If n.Contains("com.android.vending") OrElse n.Contains("play store") OrElse n.Contains("playstore") Then Return "store"
        Return Nothing
    End Function

    Private Sub UpdateGappsFileLabels()
        For Each p In gappsParts
            If p.LblFile Is Nothing Then Continue For
            If p.FilePath <> "" AndAlso File.Exists(p.FilePath) Then
                Dim warn = CheckFileFits(Path.GetFileName(p.FilePath), p.Key)
                p.LblFile.Text = "Datei: " & Path.GetFileName(p.FilePath) & If(warn <> "", "   ⚠ " & warn, "")
                p.LblFile.ForeColor = If(warn <> "", Theme.Warn, Theme.Good)
            Else
                p.FilePath = ""
                p.LblFile.Text = If(p.IsOptional, "Datei: keine (wird übersprungen)", "Datei: noch keine – in den Gapps-Ordner legen oder 'Datei wählen'")
                p.LblFile.ForeColor = If(p.IsOptional, Theme.Muted, Theme.Warn)
            End If
        Next
    End Sub

    ''' <summary>Prüft Architektur, minAPI und GSF-Version anhand des APKMirror-Dateinamens.</summary>
    Private Function CheckFileFits(fileName As String, key As String) As String
        If currentDevice Is Nothing Then Return ""
        Dim n = fileName.ToLowerInvariant()
        Dim abi = currentDevice.Abi.ToLowerInvariant()
        If abi.StartsWith("armeabi") AndAlso n.Contains("arm64") AndAlso Not n.Contains("armeabi") Then Return "64-Bit-Datei, dein Tablet braucht armeabi-v7a"
        If abi.StartsWith("arm64") AndAlso n.Contains("armeabi") AndAlso Not n.Contains("arm64") Then Return "32-Bit-Datei, besser arm64-v8a nehmen"
        Dim m = Regex.Match(n, "minapi(\d+)")
        If m.Success AndAlso currentDevice.Sdk > 0 AndAlso CInt(m.Groups(1).Value) > currentDevice.Sdk Then Return $"braucht Android-API {m.Groups(1).Value}, dein Tablet hat {currentDevice.Sdk}"
        If key = "gsf" Then
            If currentDevice.Sdk >= 30 AndAlso Regex.IsMatch(n, "(^|[^0-9])1[1-9][ ._-]") Then Return "zu neu – Version 10 nehmen"
            If currentDevice.Sdk = 28 AndAlso Regex.IsMatch(n, "(^|[^0-9])1[0-9][ ._-]") Then Return "zu neu – Version 9 nehmen"
        End If
        Return ""
    End Function

#End Region

#Region "Installieren, Reparieren, Entfernen"

    Private Async Function RefreshGoogleStatusAsync() As Task
        UpdateGappsAdvice()
        If currentDevice Is Nothing Then Return
        Dim installed = 0
        For Each p In gappsParts
            Dim r = Await adb.ShellAsync($"dumpsys package {p.Package} | grep -m1 versionName", 20000)
            Dim m = Regex.Match(r.Output, "versionName=(\S+)")
            If m.Success AndAlso installedPkgs.Contains(p.Package) Then
                p.LblState.Text = "Auf dem Tablet: installiert (" & m.Groups(1).Value & ")"
                p.LblState.ForeColor = Theme.Good
                installed += 1
            Else
                p.LblState.Text = "Auf dem Tablet: fehlt"
                p.LblState.ForeColor = If(p.IsOptional, Theme.Muted, Theme.Warn)
            End If
        Next
        Dim coreOk = gappsParts.Skip(1).All(Function(p) installedPkgs.Contains(p.Package))
        lblGoogleSummary.Text = If(coreOk, "Status: Google Play ist installiert ✔", $"Status: {installed} von 4 Google-Teilen installiert")
        lblGoogleSummary.ForeColor = If(coreOk, Theme.Good, Theme.Warn)
    End Function

    ''' <summary>Installiert .apk direkt, .apkm/.apks/.xapk als Split-Paket.</summary>
    Private Async Function InstallAppFileAsync(filePath As String) As Task(Of (Ok As Boolean, Message As String))
        Dim ext = Path.GetExtension(filePath).ToLowerInvariant()
        If ext = ".apk" Then
            Dim r = Await adb.RunAsync($"install -r -g ""{filePath}""", 10 * 60000)
            Return (r.All.Contains("Success"), AdbClient.FirstLine(r.All))
        End If
        Dim tmp = Path.Combine(Path.GetTempPath(), "FireBooster_split_" & Guid.NewGuid().ToString("N"))
        Try
            Try
                ZipFile.ExtractToDirectory(filePath, tmp, True)
            Catch ex As Exception
                Return (False, "Paket lässt sich nicht entpacken (evtl. verschlüsselt) – bitte die .apk-Variante laden.")
            End Try
            Dim apks = Directory.GetFiles(tmp, "*.apk", SearchOption.AllDirectories)
            If apks.Length = 0 Then Return (False, "Im Paket ist keine APK.")
            Dim args = "install-multiple -r -g " & String.Join(" ", apks.Select(Function(a) """" & a & """"))
            Dim r = Await adb.RunAsync(args, 10 * 60000)
            Return (r.All.Contains("Success"), AdbClient.FirstLine(r.All))
        Finally
            Try
                Directory.Delete(tmp, True)
            Catch
            End Try
        End Try
    End Function

    Private Async Function InstallGoogleAsync() As Task
        If Not RequireDevice() Then Return
        ScanGappsFolder(False)
        Dim missing = gappsParts.Where(Function(p) Not p.IsOptional AndAlso p.FilePath = "" AndAlso Not installedPkgs.Contains(p.Package)).ToList()
        If missing.Count > 0 Then
            MessageBox.Show(Me, "Es fehlen noch Dateien:" & vbLf & vbLf & String.Join(vbLf, missing.Select(Function(p) "• " & p.Title.Substring(4))) & vbLf & vbLf &
                            "Lade sie über 'Download-Seite' und lege sie in den Gapps-Ordner.", "Google Play", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If
        Dim warnings = gappsParts.Where(Function(p) p.FilePath <> "").Select(Function(p) (p, CheckFileFits(Path.GetFileName(p.FilePath), p.Key))).Where(Function(x) x.Item2 <> "").ToList()
        If warnings.Count > 0 Then
            Dim msg = "Diese Dateien passen vermutlich nicht zu deinem Tablet:" & vbLf & vbLf &
                      String.Join(vbLf, warnings.Select(Function(w) "• " & w.Item1.Title.Substring(4) & ": " & w.Item2)) & vbLf & vbLf & "Trotzdem installieren?"
            If MessageBox.Show(Me, msg, "Google Play", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) <> DialogResult.Yes Then Return
        End If

        Await RunBusy("Installiere Google Play …", Async Function()
                                                      Dim i = 0
                                                      SetProgress(0, gappsParts.Count + 1)
                                                      For Each p In gappsParts
                                                          i += 1
                                                          Dim name = p.Title.Substring(4)
                                                          If p.FilePath = "" Then
                                                              Log(If(installedPkgs.Contains(p.Package), $"• {name}: schon installiert, keine Datei – übersprungen.", $"• {name}: keine Datei – übersprungen."))
                                                              Continue For
                                                          End If
                                                          Log($"Installiere {name} …")
                                                          Dim res = Await InstallAppFileAsync(p.FilePath)
                                                          If res.Ok Then
                                                              Log($"✔ {name} installiert")
                                                          ElseIf p.IsOptional Then
                                                              Log($"• {name}: {res.Message} – nicht schlimm, geht weiter.")
                                                          ElseIf res.Message.Contains("VERSION_DOWNGRADE") Then
                                                              Log($"• {name}: auf dem Tablet ist schon eine neuere Version – passt.")
                                                          Else
                                                              Log($"✖ {name}: {res.Message}")
                                                              Log("Abgebrochen. Prüfe, ob die Datei zu deinem Fire OS passt (siehe 'Passende Version').")
                                                              Await RefreshPackagesAsync()
                                                              Await RefreshGoogleStatusAsync()
                                                              Return
                                                          End If
                                                          SetProgress(i, gappsParts.Count + 1)
                                                      Next
                                                      ' Play Store ein zweites Mal installieren – verhindert den bekannten Absturz beim ersten Start
                                                      Dim store = gappsParts(3)
                                                      If store.FilePath <> "" Then
                                                          Log("Installiere Play Store erneut (Absturz-Fix) …")
                                                          Await InstallAppFileAsync(store.FilePath)
                                                      End If
                                                      Await adb.ShellAsync("dumpsys deviceidle whitelist +com.google.android.gms", 15000)
                                                      Log("✔ Google-Dienste aus der Akku-Optimierung genommen (Benachrichtigungen kommen an).")
                                                      SetProgress(gappsParts.Count + 1, gappsParts.Count + 1)
                                                      Await RefreshPackagesAsync()
                                                      Await RefreshGoogleStatusAsync()
                                                      Log("════════ Google Play installiert ════════")
                                                      Log("Jetzt: Tablet neu starten, 5–10 Minuten im WLAN warten, dann Play Store öffnen und anmelden.")
                                                  End Function)
    End Function

    Private Async Function RepairGoogleAsync() As Task
        If Not RequireDevice() Then Return
        If MessageBox.Show(Me, "Daten von Play Store und Play-Diensten leeren? Danach musst du dein Google-Konto evtl. neu anmelden.", "Reparieren", MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then Return
        Await RunBusy("Repariere Google-Dienste …", Async Function()
                                                       For Each pkg In {"com.android.vending", "com.google.android.gms", "com.google.android.gsf"}
                                                           If Not installedPkgs.Contains(pkg) Then Continue For
                                                           Await adb.ShellAsync("am force-stop " & pkg, 15000)
                                                           Dim r = Await adb.ShellAsync("pm clear " & pkg, 30000)
                                                           Log($"{If(r.All.Contains("Success"), "✔", "✖")} Daten geleert: {pkg}")
                                                       Next
                                                       Await adb.ShellAsync("dumpsys deviceidle whitelist +com.google.android.gms", 15000)
                                                       Log("Fertig. Tablet neu starten und ein paar Minuten warten.")
                                                   End Function)
    End Function

    Private Async Function RemoveGoogleAsync() As Task
        If Not RequireDevice() Then Return
        If MessageBox.Show(Me, "Play Store, Play-Dienste, Services Framework und Account Manager vom Tablet löschen? Apps aus dem Play Store bleiben, laufen aber evtl. nicht mehr richtig.", "Google entfernen", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) <> DialogResult.Yes Then Return
        Await RunBusy("Entferne Google-Dienste …", Async Function()
                                                      For Each p In Enumerable.Reverse(gappsParts)
                                                          If Not installedPkgs.Contains(p.Package) Then Continue For
                                                          Dim r = Await adb.RunAsync("uninstall " & p.Package, 60000)
                                                          Log($"{If(r.All.Contains("Success"), "✔ entfernt", "✖ " & AdbClient.FirstLine(r.All))}: {p.Title.Substring(4)}")
                                                      Next
                                                      Await RefreshPackagesAsync()
                                                      Await RefreshGoogleStatusAsync()
                                                  End Function)
    End Function

#End Region

End Class
