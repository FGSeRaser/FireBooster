' Fire Booster – von FGSeRaser (https://github.com/FGSeRaser)
' Fire Shield (Firewall pro App auf dem Tablet) installieren, einrichten und steuern.
Imports System.IO
Imports System.Net.Http
Imports System.Text.RegularExpressions

Partial Public Class MainForm

    Private Const ShieldPkg As String = "de.fgseraser.fireshield"
    Private Const ShieldApkUrl As String = "https://github.com/FGSeRaser/Fire-Shield/releases/latest/download/FireShield.apk"
    Private Const ShieldRepo As String = "https://github.com/FGSeRaser/Fire-Shield"

    Private Shared ReadOnly Property ShieldApkPath As String
        Get
            Return Path.Combine(AdbClient.ToolsDir, "FireShield.apk")
        End Get
    End Property

    Private lblShieldState As Label
    Private lblShieldApk As Label
    Private chkShAds As CheckBox
    Private chkShUpdates As CheckBox
    Private chkShAlexa As CheckBox
    Private chkShAlwaysOn As CheckBox
    Private shieldApkOverride As String = ""

#Region "Seite"

    Private Function BuildShieldPage() As Control
        Dim stack As TableLayoutPanel = Nothing
        Dim page = ScrollPage(stack)

        Dim intro = Card("Fire Shield – Firewall für Amazon-Apps",
                         "Für alles, was Amazon nicht mehr abschalten lässt: Fire Shield läuft auf dem Tablet und nimmt den gewählten Amazon-Apps das Internet weg. Keine neue Werbung, kein Tracking, keine Updates. Alle anderen Apps laufen ganz normal am Schutz vorbei – kein Tempo-Verlust, der Werbeblocker-DNS bleibt aktiv.")
        lblShieldState = Theme.MakeLabel("Status: –", 11, True, Theme.Muted)
        intro.Controls.Add(lblShieldState)
        stack.Controls.Add(intro)

        Dim what = Card("Was gesperrt wird")
        chkShAds = Theme.MakeCheck("Amazon-Werbung & Tracking (Sperrbildschirm-Werbung, Spotlight, Angebote, Metriken)", True)
        chkShUpdates = Theme.MakeCheck("Fire-OS-Updates (so macht es auch die Fire Toolbox)", False)
        chkShAlexa = Theme.MakeCheck("Alexa", False)
        chkShAlwaysOn = Theme.MakeCheck("Nach Neustart automatisch starten (Always-on-VPN)", True)
        what.Controls.Add(chkShAds)
        what.Controls.Add(chkShUpdates)
        what.Controls.Add(chkShAlexa)
        what.Controls.Add(chkShAlwaysOn)
        what.Controls.Add(WrapLabel("Weitere Apps kannst du direkt in der Fire-Shield-App auf dem Tablet an- und abhaken – die bleiben erhalten.", Theme.Muted, 9))
        stack.Controls.Add(what)

        Dim act = Card("Einrichten")
        Dim row1 = Theme.ButtonRow()
        Dim bSetup = Theme.MakeButton("Installieren & einrichten", True)
        AddHandler bSetup.Click, Async Sub(s, e) Await SetupShieldAsync()
        Dim bOn = Theme.MakeButton("Schutz an")
        AddHandler bOn.Click, Async Sub(s, e)
                                  If Not RequireDevice() OrElse Not RequireShield() Then Return
                                  Await RunBusy("Schalte Fire Shield ein …", Function() ApplyShieldSelectionAsync(True))
                              End Sub
        Dim bOff = Theme.MakeButton("Schutz aus")
        AddHandler bOff.Click, Async Sub(s, e)
                                   If Not RequireDevice() OrElse Not RequireShield() Then Return
                                   Await RunBusy("Schalte Fire Shield aus …", Async Function()
                                                                                Log("Fire Shield: " & Await ShieldCommandAsync("--ez enable false"))
                                                                                Await RefreshShieldStatusAsync()
                                                                            End Function)
                               End Sub
        Dim bApp = Theme.MakeButton("App auf Tablet öffnen")
        AddHandler bApp.Click, Async Sub(s, e)
                                   If Not RequireDevice() OrElse Not RequireShield() Then Return
                                   Await RunBusy("Öffne Fire Shield …", Async Function()
                                                                           Await adb.ShellAsync($"am start -n {ShieldPkg}/.MainActivity", 15000)
                                                                       End Function)
                               End Sub
        row1.Controls.Add(bSetup)
        row1.Controls.Add(bOn)
        row1.Controls.Add(bOff)
        row1.Controls.Add(bApp)
        act.Controls.Add(row1)

        lblShieldApk = WrapLabel("", Theme.Muted, 9)
        act.Controls.Add(lblShieldApk)
        Dim row2 = Theme.ButtonRow()
        Dim bDl = Theme.MakeButton("Neueste Version von GitHub laden")
        AddHandler bDl.Click, Async Sub(s, e)
                                  Await RunBusy("Lade Fire Shield …", Async Function()
                                                                        shieldApkOverride = ""
                                                                        Await DownloadShieldApkAsync()
                                                                    End Function)
                              End Sub
        Dim bPick = Theme.MakeButton("APK wählen …")
        AddHandler bPick.Click, Sub(s, e)
                                    Using dlg As New OpenFileDialog With {.Filter = "Fire Shield (*.apk)|*.apk", .Title = "FireShield.apk wählen"}
                                        If dlg.ShowDialog(Me) = DialogResult.OK Then
                                            shieldApkOverride = dlg.FileName
                                            UpdateShieldApkLabel()
                                        End If
                                    End Using
                                End Sub
        Dim bDel = Theme.MakeButton("Fire Shield entfernen")
        AddHandler bDel.Click, Async Sub(s, e) Await RemoveShieldAsync()
        Dim bRepo As New LinkLabel With {.Text = ShieldRepo, .AutoSize = True, .LinkColor = Theme.Accent, .ActiveLinkColor = Theme.AccentHover,
                                          .Font = Theme.UiFont(9.5F), .Margin = New Padding(0, 14, 0, 0)}
        AddHandler bRepo.LinkClicked, Sub(s, e) OpenUrl(ShieldRepo)
        row2.Controls.Add(bDl)
        row2.Controls.Add(bPick)
        row2.Controls.Add(bDel)
        row2.Controls.Add(bRepo)
        act.Controls.Add(row2)
        stack.Controls.Add(act)

        Dim note = Card("Gut zu wissen")
        note.Controls.Add(WrapLabel("•  Es kann immer nur eine VPN-App laufen. Startest du eine andere VPN-App, pausiert Fire Shield.", Theme.Muted))
        note.Controls.Add(WrapLabel("•  Oben in der Statusleiste erscheint ein Schlüssel-Symbol – das ist normal und zeigt, dass der Schutz läuft.", Theme.Muted))
        note.Controls.Add(WrapLabel("•  Werbung, die schon auf dem Tablet gespeichert ist, kann noch eine Weile auftauchen; neue kommt nicht mehr nach.", Theme.Muted))
        stack.Controls.Add(note)

        UpdateShieldApkLabel()
        Return page
    End Function

    Private Sub UpdateShieldApkLabel()
        If lblShieldApk Is Nothing Then Return
        Dim p = CurrentShieldApk()
        lblShieldApk.Text = If(p <> "", "APK: " & p, "APK: noch keine – wird beim Einrichten automatisch von GitHub geladen.")
    End Sub

    Private Function CurrentShieldApk() As String
        If shieldApkOverride <> "" AndAlso File.Exists(shieldApkOverride) Then Return shieldApkOverride
        If File.Exists(ShieldApkPath) Then Return ShieldApkPath
        Return ""
    End Function

#End Region

#Region "Logik"

    Private Function RequireShield() As Boolean
        If installedPkgs.Contains(ShieldPkg) Then Return True
        MessageBox.Show(Me, "Fire Shield ist noch nicht auf dem Tablet. Klicke zuerst auf 'Installieren & einrichten'.", "Fire Shield", MessageBoxButtons.OK, MessageBoxIcon.Information)
        Return False
    End Function

    Private Async Function DownloadShieldApkAsync() As Task(Of Boolean)
        Try
            Directory.CreateDirectory(AdbClient.ToolsDir)
            Log("Lade Fire Shield von GitHub …")
            Using http As New HttpClient()
                http.Timeout = TimeSpan.FromMinutes(3)
                Dim bytes = Await http.GetByteArrayAsync(ShieldApkUrl)
                Await File.WriteAllBytesAsync(ShieldApkPath, bytes)
            End Using
            Log($"✔ Fire Shield geladen ({ShieldApkPath})")
            UpdateShieldApkLabel()
            Return True
        Catch ex As Exception
            Log("✖ Download nicht möglich: " & ex.Message)
            Log("Gibt es schon ein Release auf " & ShieldRepo & "? Sonst die APK mit 'APK wählen …' auswählen.")
            Return False
        End Try
    End Function

    ''' <summary>Schickt einen Befehl an Fire Shield (nur über ADB erlaubt) und gibt den Status zurück.</summary>
    Private Async Function ShieldCommandAsync(extras As String) As Task(Of String)
        Dim r = Await adb.ShellAsync($"am broadcast -n {ShieldPkg}/.CommandReceiver -a {ShieldPkg}.COMMAND {extras}".Trim(), 20000)
        Dim m = Regex.Match(r.All, "data=""([^""]*)""")
        Return If(m.Success, m.Groups(1).Value.Replace("_", " "), AdbClient.FirstLine(r.All))
    End Function

    Private Async Function RefreshShieldStatusAsync() As Task
        If lblShieldState Is Nothing Then Return
        If currentDevice Is Nothing Then
            lblShieldState.Text = "Status: –"
            lblShieldState.ForeColor = Theme.Muted
            Return
        End If
        If Not installedPkgs.Contains(ShieldPkg) Then
            lblShieldState.Text = "Status: nicht installiert"
            lblShieldState.ForeColor = Theme.Muted
            Return
        End If
        Dim st = Await ShieldCommandAsync("")
        Dim running = st.Contains("running=true")
        Dim active = Regex.Match(st, "active=(\d+)")
        Dim dropped = Regex.Match(st, "dropped=(\d+)")
        If running Then
            lblShieldState.Text = $"Status: AKTIV – {If(active.Success, active.Groups(1).Value, "?")} Apps ohne Internet, {If(dropped.Success, dropped.Groups(1).Value, "0")} Verbindungen abgefangen"
            lblShieldState.ForeColor = Theme.Good
        Else
            Dim problem = Regex.Match(st, "(problem|last)=(.+)$")
            lblShieldState.Text = "Status: installiert, Schutz aus" & If(problem.Success, " – " & problem.Groups(2).Value, "")
            lblShieldState.ForeColor = Theme.Warn
        End If
    End Function

    ''' <summary>Amazon-Pakete, die laut Auswahl gesperrt bzw. freigegeben werden sollen (nur die, die es auf dem Tablet gibt).</summary>
    Private Function ShieldSelection() As (Add As List(Of String), Remove As List(Of String))
        Dim ads = Catalog.Entries.Where(Function(c) c.Category = Catalog.CatAds OrElse c.Category = Catalog.CatTracking).Select(Function(c) c.Package)
        Dim alexa = Catalog.ByCategory(Catalog.CatAlexa).Select(Function(c) c.Package)
        Dim groups = {(chkShAds.Checked, ads.ToList()), (chkShUpdates.Checked, Catalog.OtaPackages.ToList()), (chkShAlexa.Checked, alexa.ToList())}
        Dim add As New List(Of String), remove As New List(Of String)
        For Each g In groups
            Dim present = g.Item2.Where(Function(p) allPkgs.Contains(p)).ToList()
            If g.Item1 Then add.AddRange(present) Else remove.AddRange(present)
        Next
        Return (add.Distinct().ToList(), remove.Distinct().Except(add).ToList())
    End Function

    Private Async Function ApplyShieldSelectionAsync(enable As Boolean) As Task
        Await RefreshPackagesAsync()
        Dim sel = ShieldSelection()
        Dim extras = ""
        If sel.Add.Count > 0 Then extras &= " --es add " & String.Join(",", sel.Add)
        If sel.Remove.Count > 0 Then extras &= " --es remove " & String.Join(",", sel.Remove)
        If enable Then extras &= " --ez enable true"
        Log($"Fire Shield: {sel.Add.Count} Amazon-Apps sperren …")
        Dim st = Await ShieldCommandAsync(extras)
        Log("Fire Shield: " & st)
        Await Task.Delay(1500)
        Await RefreshShieldStatusAsync()
        If enable AndAlso Not lblShieldState.Text.Contains("AKTIV") Then
            Log("⚠ Schutz läuft noch nicht. Öffne Fire Shield auf dem Tablet ('App auf Tablet öffnen'), tippe auf 'Schutz einschalten' und erlaube die VPN-Verbindung einmal.")
        End If
    End Function

    Private Async Function SetupShieldAsync() As Task
        If Not RequireDevice() Then Return
        Await RunBusy("Richte Fire Shield ein …", Async Function()
                                                     ' 1) APK besorgen (vorhanden, gewählt oder von GitHub)
                                                     Dim apk = CurrentShieldApk()
                                                     If apk = "" Then
                                                         If Not Await DownloadShieldApkAsync() Then Return
                                                         apk = CurrentShieldApk()
                                                     End If

                                                     ' 2) Installieren
                                                     Log("Installiere Fire Shield …")
                                                     Dim res = Await InstallAppFileAsync(apk)
                                                     If res.Ok Then
                                                         Log("✔ Fire Shield installiert")
                                                     ElseIf res.Message.Contains("UPDATE_INCOMPATIBLE") Then
                                                         Log("Andere Signatur auf dem Tablet – alte Fire Shield wird ersetzt …")
                                                         Await adb.RunAsync("uninstall " & ShieldPkg, 60000)
                                                         res = Await InstallAppFileAsync(apk)
                                                         If Not res.Ok Then Log("✖ " & res.Message) : Return
                                                     Else
                                                         Log("✖ Installation fehlgeschlagen: " & res.Message)
                                                         Return
                                                     End If

                                                     ' 3) Rechte: VPN ohne Nachfrage, kein Akku-Sparen, Benachrichtigung
                                                     Await adb.ShellAsync($"appops set {ShieldPkg} ACTIVATE_VPN allow", 15000)
                                                     Dim chk = Await adb.ShellAsync($"appops get {ShieldPkg} ACTIVATE_VPN", 15000)
                                                     Log(If(chk.Output.Contains("allow"), "✔ VPN-Erlaubnis erteilt", "⚠ VPN-Erlaubnis konnte nicht gesetzt werden – am Tablet einmal bestätigen."))
                                                     Await adb.ShellAsync($"dumpsys deviceidle whitelist +{ShieldPkg}", 15000)
                                                     If currentDevice.Sdk >= 33 Then Await adb.ShellAsync($"pm grant {ShieldPkg} android.permission.POST_NOTIFICATIONS", 15000)

                                                     ' 4) Nach Neustart automatisch (Always-on-VPN)
                                                     If chkShAlwaysOn.Checked Then
                                                         Await PutSettingAsync("secure", "always_on_vpn_app", ShieldPkg)
                                                         Await PutSettingAsync("secure", "always_on_vpn_lockdown", "0")
                                                         Log("✔ Always-on-VPN eingetragen (greift ab dem nächsten Neustart)")
                                                     End If

                                                     ' 5) Amazon-Apps auswählen und Schutz einschalten
                                                     Await ApplyShieldSelectionAsync(True)
                                                     Log("════════ Fire Shield eingerichtet ════════")
                                                 End Function)
    End Function

    Private Async Function RemoveShieldAsync() As Task
        If Not RequireDevice() OrElse Not RequireShield() Then Return
        If MessageBox.Show(Me, "Fire Shield vom Tablet entfernen? Die Amazon-Apps bekommen dann wieder Internet.", "Fire Shield", MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then Return
        Await RunBusy("Entferne Fire Shield …", Async Function()
                                                   Await ShieldCommandAsync("--ez enable false")
                                                   Dim r = Await adb.RunAsync("uninstall " & ShieldPkg, 60000)
                                                   Log(If(r.All.Contains("Success"), "✔ Fire Shield entfernt", "✖ " & AdbClient.FirstLine(r.All)))
                                                   Await RestoreSettingsAsync({"secure/always_on_vpn_app", "secure/always_on_vpn_lockdown"})
                                                   Await RefreshPackagesAsync()
                                                   Await RefreshShieldStatusAsync()
                                               End Function)
    End Function

    ''' <summary>Setzt einzelne von Fire Booster geänderte Einstellungen auf den alten Wert zurück.</summary>
    Private Async Function RestoreSettingsAsync(keys As String()) As Task
        Dim dj = journal.ForDevice(currentDevice.Key)
        For Each k In keys
            Dim old As String = Nothing
            If Not dj.Settings.TryGetValue(k, old) Then Continue For
            Dim parts = k.Split("/"c)
            Dim r = If(old = "null",
                       Await adb.ShellAsync($"settings delete {parts(0)} {parts(1)}", 15000),
                       Await adb.ShellAsync($"settings put {parts(0)} {parts(1)} {old}", 15000))
            If r.ExitCode = 0 Then dj.Settings.Remove(k)
        Next
        journal.Save()
    End Function

#End Region

End Class
