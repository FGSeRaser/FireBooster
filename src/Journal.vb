' Fire Booster – von FGSeRaser (https://github.com/FGSeRaser)
' Merkt sich jede Änderung pro Tablet, damit alles rückgängig gemacht werden kann.
Imports System.IO
Imports System.Text.Json

Public Class JournalEntry
    Public Property Package As String
    Public Property Action As String   ' "disabled", "removed" oder "restricted" (gezähmt)
    Public Property Time As DateTime
End Class

Public Class DeviceJournal
    Public Property Name As String = ""
    Public Property Packages As New List(Of JournalEntry)
    ''' <summary>Originalwerte geänderter Einstellungen, Schlüssel "global/KEY" → alter Wert ("null" = war nicht gesetzt).</summary>
    Public Property Settings As New Dictionary(Of String, String)
End Class

Public Class JournalData
    Public Property Devices As New Dictionary(Of String, DeviceJournal)
End Class

Public Class Journal
    Public Shared ReadOnly Property DataDir As String = Path.Combine(AppContext.BaseDirectory, "Daten")
    Private ReadOnly filePath As String = Path.Combine(DataDir, "journal.json")
    Private data As New JournalData()

    Public Sub New()
        Try
            If File.Exists(filePath) Then
                data = If(JsonSerializer.Deserialize(Of JournalData)(File.ReadAllText(filePath)), New JournalData())
            End If
        Catch
            ' Kaputte Datei sichern statt überschreiben
            Try
                File.Copy(filePath, filePath & ".defekt", True)
            Catch
            End Try
            data = New JournalData()
        End Try
    End Sub

    Public Function ForDevice(key As String, Optional name As String = "") As DeviceJournal
        Dim dj As DeviceJournal = Nothing
        If Not data.Devices.TryGetValue(key, dj) Then
            dj = New DeviceJournal()
            data.Devices(key) = dj
        End If
        If name <> "" Then dj.Name = name
        Return dj
    End Function

    Public Sub AddPackage(key As String, pkg As String, action As String)
        Dim dj = ForDevice(key)
        dj.Packages.RemoveAll(Function(e) e.Package = pkg)
        dj.Packages.Add(New JournalEntry With {.Package = pkg, .Action = action, .Time = DateTime.Now})
        Save()
    End Sub

    Public Function ActionOf(key As String, pkg As String) As String
        Dim dj As DeviceJournal = Nothing
        If Not data.Devices.TryGetValue(key, dj) Then Return ""
        Dim e = dj.Packages.FirstOrDefault(Function(x) x.Package = pkg)
        Return If(e Is Nothing, "", e.Action)
    End Function

    Public Sub RemovePackage(key As String, pkg As String)
        ForDevice(key).Packages.RemoveAll(Function(e) e.Package = pkg)
        Save()
    End Sub

    Public Sub Save()
        Directory.CreateDirectory(DataDir)
        Dim opts As New JsonSerializerOptions With {.WriteIndented = True}
        File.WriteAllText(filePath, JsonSerializer.Serialize(data, opts))
    End Sub
End Class
