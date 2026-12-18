' Fire Booster – von FGSeRaser (https://github.com/FGSeRaser)
Imports System.Diagnostics
Imports System.IO
Imports System.IO.Compression
Imports System.Net.Http
Imports System.Text
Imports System.Threading

Public Class AdbResult
    Public Property ExitCode As Integer
    Public Property Output As String = ""
    Public Property [Error] As String = ""
    Public Property TimedOut As Boolean

    Public ReadOnly Property All As String
        Get
            Return (Output & vbLf & [Error]).Trim()
        End Get
    End Property
End Class

Public Class DeviceInfo
    Public Property Serial As String = ""
    Public Property State As String = ""
    Public Property Model As String = ""
    Public Property DisplayName As String = ""
    Public Property FireOS As String = ""
    Public Property Sdk As Integer
    Public Property HardwareSerial As String = ""
    Public Property Manufacturer As String = ""
    Public Property Abi As String = ""

    Public ReadOnly Property IsFire As Boolean
        Get
            Return FireOS <> "" OrElse Manufacturer.Equals("Amazon", StringComparison.OrdinalIgnoreCase)
        End Get
    End Property

    Public ReadOnly Property Key As String
        Get
            Return If(HardwareSerial <> "", HardwareSerial, Serial)
        End Get
    End Property

    Public Overrides Function ToString() As String
        Select Case State
            Case "device"
                Return If(DisplayName <> "", DisplayName, Model) & "  (" & Serial & ")"
            Case "unauthorized"
                Return Serial & "  – bitte am Tablet erlauben"
            Case Else
                Return Serial & "  – " & State
        End Select
    End Function
End Class

Public Class AdbClient
    Public Const PlatformToolsUrl As String = "https://dl.google.com/android/repository/platform-tools-latest-windows.zip"

    Public Shared ReadOnly Property ToolsDir As String = Path.Combine(AppContext.BaseDirectory, "tools")

    Public Property AdbPath As String = ""
    Public Property Serial As String = ""

    Public ReadOnly Property Available As Boolean
        Get
            Return AdbPath <> "" AndAlso File.Exists(AdbPath)
        End Get
    End Property

    ''' <summary>Sucht adb.exe zuerst im eigenen tools-Ordner, dann im PATH.</summary>
    Public Function FindAdb() As Boolean
        Dim local = Path.Combine(ToolsDir, "platform-tools", "adb.exe")
        If File.Exists(local) Then AdbPath = local : Return True
        Dim pathVar = Environment.GetEnvironmentVariable("PATH")
        If pathVar IsNot Nothing Then
            For Each folder As String In pathVar.Split(Path.PathSeparator)
                Try
                    Dim candidate = Path.Combine(folder.Trim(""""c), "adb.exe")
                    If File.Exists(candidate) Then AdbPath = candidate : Return True
                Catch
                End Try
            Next
        End If
        AdbPath = ""
        Return False
    End Function

    ''' <summary>Lädt die aktuellen Google Platform-Tools herunter und entpackt sie nach tools\platform-tools.</summary>
    Public Async Function DownloadPlatformToolsAsync(report As IProgress(Of String)) As Task
        Directory.CreateDirectory(ToolsDir)
        Dim zipPath = Path.Combine(ToolsDir, "platform-tools.zip")
        report?.Report("Lade ADB (Google Platform-Tools) herunter …")
        Using http As New HttpClient()
            http.Timeout = TimeSpan.FromMinutes(5)
            Using resp = Await http.GetAsync(PlatformToolsUrl, HttpCompletionOption.ResponseHeadersRead)
                resp.EnsureSuccessStatusCode()
                Dim total = resp.Content.Headers.ContentLength
                Using src = Await resp.Content.ReadAsStreamAsync(), dst = File.Create(zipPath)
                    Dim buffer(81919) As Byte
                    Dim read As Integer
                    Dim done As Long = 0
                    Dim lastPct = -1
                    Do
                        read = Await src.ReadAsync(buffer, 0, buffer.Length)
                        If read <= 0 Then Exit Do
                        Await dst.WriteAsync(buffer, 0, read)
                        done += read
                        If total.HasValue AndAlso total.Value > 0 Then
                            Dim pct = CInt(done * 100 \ total.Value)
                            If pct \ 20 <> lastPct \ 20 Then report?.Report($"Download: {pct} %") : lastPct = pct
                        End If
                    Loop
                End Using
            End Using
        End Using

        ' Laufenden ADB-Server beenden, sonst ist adb.exe gesperrt
        If Available Then
            Try
                Await RunRawAsync("kill-server", 10000)
            Catch
            End Try
        End If

        report?.Report("Entpacke …")
        ZipFile.ExtractToDirectory(zipPath, ToolsDir, True)
        File.Delete(zipPath)
        FindAdb()
        report?.Report("ADB ist bereit: " & AdbPath)
    End Function

    Public Function RunAsync(args As String, Optional timeoutMs As Integer = 120000) As Task(Of AdbResult)
        Dim prefix = If(Serial <> "", "-s " & Serial & " ", "")
        Return RunRawAsync(prefix & args, timeoutMs)
    End Function

    Public Function ShellAsync(command As String, Optional timeoutMs As Integer = 120000) As Task(Of AdbResult)
        Return RunAsync("shell " & command, timeoutMs)
    End Function

    Public Async Function RunRawAsync(args As String, Optional timeoutMs As Integer = 120000) As Task(Of AdbResult)
        If Not Available Then Throw New InvalidOperationException("ADB wurde nicht gefunden.")
        Dim psi As New ProcessStartInfo(AdbPath, args) With {
            .UseShellExecute = False,
            .RedirectStandardOutput = True,
            .RedirectStandardError = True,
            .CreateNoWindow = True,
            .StandardOutputEncoding = Encoding.UTF8,
            .StandardErrorEncoding = Encoding.UTF8
        }
        Dim result As New AdbResult()
        Using p As New Process With {.StartInfo = psi}
            p.Start()
            Dim outTask = p.StandardOutput.ReadToEndAsync()
            Dim errTask = p.StandardError.ReadToEndAsync()
            Using cts As New CancellationTokenSource(timeoutMs)
                Try
                    Await p.WaitForExitAsync(cts.Token)
                Catch ex As OperationCanceledException
                    result.TimedOut = True
                    Try
                        p.Kill(True)
                    Catch
                    End Try
                End Try
            End Using
            result.Output = (Await outTask).Replace(vbCr, "")
            result.Error = (Await errTask).Replace(vbCr, "")
            result.ExitCode = If(result.TimedOut, -1, p.ExitCode)
        End Using
        Return result
    End Function

    ''' <summary>Liest "adb devices -l" aus.</summary>
    Public Async Function ListDevicesAsync() As Task(Of List(Of DeviceInfo))
        Dim r = Await RunRawAsync("devices -l", 15000)
        Return ParseDevices(r.Output)
    End Function

    Public Shared Function ParseDevices(output As String) As List(Of DeviceInfo)
        Dim list As New List(Of DeviceInfo)
        For Each raw In output.Split(Chars.Lf)
            Dim line = raw.Trim()
            If line = "" OrElse line.StartsWith("List of devices") OrElse line.StartsWith("*") Then Continue For
            Dim parts = line.Split({" "c, Chars.Tab}, StringSplitOptions.RemoveEmptyEntries)
            If parts.Length < 2 Then Continue For
            Dim d As New DeviceInfo With {.Serial = parts(0), .State = parts(1)}
            For Each p In parts
                If p.StartsWith("model:") Then d.Model = p.Substring(6)
            Next
            list.Add(d)
        Next
        Return list
    End Function

    ''' <summary>Fragt Modell, Fire-OS-Version usw. vom Gerät ab.</summary>
    Public Async Function LoadDeviceDetailsAsync(d As DeviceInfo) As Task
        Dim r = Await RunRawAsync("-s " & d.Serial & " shell getprop ro.product.model; getprop ro.build.mktg.fireos; getprop ro.build.version.sdk; getprop ro.serialno; getprop ro.product.manufacturer; getprop ro.build.version.name; getprop ro.product.cpu.abi", 20000)
        Dim lines = r.Output.Split(Chars.Lf)
        Dim at = Function(i As Integer) If(i < lines.Length, lines(i).Trim(), "")
        If at(0) <> "" Then d.Model = at(0)
        d.FireOS = at(1)
        If d.FireOS = "" AndAlso at(5).StartsWith("Fire OS", StringComparison.OrdinalIgnoreCase) Then
            d.FireOS = at(5).Split("("c)(0).Trim()
        End If
        Dim sdk As Integer
        If Integer.TryParse(at(2), sdk) Then d.Sdk = sdk
        d.HardwareSerial = at(3)
        d.Manufacturer = at(4)
        d.Abi = at(6)
        d.DisplayName = FireModels.NameFor(d.Model)
    End Function

    Public Shared Function ParsePackages(output As String) As HashSet(Of String)
        Dim set1 As New HashSet(Of String)(StringComparer.Ordinal)
        For Each raw In output.Split(Chars.Lf)
            Dim line = raw.Trim()
            If line.StartsWith("package:") Then set1.Add(line.Substring(8).Trim())
        Next
        Return set1
    End Function

    Public Shared Function FirstLine(text As String) As String
        For Each l In text.Split(Chars.Lf)
            Dim t = l.Trim()
            If t <> "" Then Return If(t.Length > 140, t.Substring(0, 140) & "…", t)
        Next
        Return "(keine Ausgabe)"
    End Function
End Class

''' <summary>Bekannte Modellkennungen der Fire-Tablets.</summary>
Public Module FireModels
    Private ReadOnly Names As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase) From {
        {"KFKAWI", "Fire HD 8 (2018)"},
        {"KFMUWI", "Fire 7 (2019)"},
        {"KFMAWI", "Fire HD 10 (2019)"},
        {"KFONWI", "Fire HD 8 (2020)"},
        {"KFTRWI", "Fire HD 10 (2021)"},
        {"KFTRPWI", "Fire HD 10 Plus (2021)"},
        {"KFQUWI", "Fire 7 (2022)"},
        {"KFRAWI", "Fire HD 8 (2022)"},
        {"KFRAPWI", "Fire HD 8 Plus (2022)"},
        {"KFSNWI", "Fire Max 11 (2023)"},
        {"KFTUWI", "Fire HD 10 (2023)"}
    }

    Public Function NameFor(model As String) As String
        Dim n As String = Nothing
        If Names.TryGetValue(model, n) Then Return "Amazon " & n
        Return model
    End Function
End Module

Friend Module Chars
    Public ReadOnly Lf As Char = Convert.ToChar(10)
    Public ReadOnly Tab As Char = Convert.ToChar(9)
End Module
