Imports System.IO
Imports System.Text
Imports System.Text.Json
Imports System.Text.Json.Serialization

' 曲台帳の保持・検索・削除の取り消しと、JSON保存/読み込み。
' 削除は即時確定せず、直前の1件を「元に戻す」で復元できる。

Public Class TrackLedger
    Private ReadOnly _tracks As New List(Of TrackEntry)
    Private _removed As TrackEntry = Nothing
    Private _removedIndex As Integer = -1

    Public ReadOnly Property Tracks As IReadOnlyList(Of TrackEntry)
        Get
            Return _tracks
        End Get
    End Property

    Public ReadOnly Property CanUndoRemove As Boolean
        Get
            Return _removed IsNot Nothing
        End Get
    End Property

    Public Sub ReplaceAll(entries As IEnumerable(Of TrackEntry))
        _tracks.Clear()
        If entries IsNot Nothing Then _tracks.AddRange(entries)
        _removed = Nothing
        _removedIndex = -1
    End Sub

    Public Function Add(entry As TrackEntry) As String
        Dim err = Validate(entry)
        If err <> "" Then Return err
        If String.IsNullOrWhiteSpace(entry.Id) Then entry.Id = Guid.NewGuid().ToString("N")
        _tracks.Add(entry)
        Return ""
    End Function

    Public Function Update(entry As TrackEntry) As String
        Dim err = Validate(entry)
        If err <> "" Then Return err
        Dim idx = _tracks.FindIndex(Function(t) t.Id = entry.Id)
        If idx < 0 Then Return "更新対象の曲が見つかりません。"
        _tracks(idx) = entry
        Return ""
    End Function

    Public Function RemoveById(id As String) As Boolean
        Dim idx = _tracks.FindIndex(Function(t) t.Id = id)
        If idx < 0 Then Return False
        _removed = _tracks(idx)
        _removedIndex = idx
        _tracks.RemoveAt(idx)
        Return True
    End Function

    Public Function UndoRemove() As Boolean
        If _removed Is Nothing Then Return False
        Dim idx = Math.Max(0, Math.Min(_removedIndex, _tracks.Count))
        _tracks.Insert(idx, _removed)
        _removed = Nothing
        _removedIndex = -1
        Return True
    End Function

    Public Function FindById(id As String) As TrackEntry
        Return _tracks.FirstOrDefault(Function(t) t.Id = id)
    End Function

    Public Function Search(keyword As String) As List(Of TrackEntry)
        Dim kw = If(keyword, "").Trim()
        If kw = "" Then Return New List(Of TrackEntry)(_tracks)
        Return _tracks.Where(Function(t) _
            t.Title.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0 OrElse
            t.Author.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0 OrElse
            t.SourceName.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0 OrElse
            t.TermsMemo.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0).ToList()
    End Function

    Public Shared Function Validate(entry As TrackEntry) As String
        If entry Is Nothing Then Return "曲データがありません。"
        If String.IsNullOrWhiteSpace(entry.Title) Then Return "曲名を入力してください。"
        If Not String.IsNullOrWhiteSpace(entry.CheckedDate) Then
            Dim d As DateTime
            If Not DateTime.TryParseExact(entry.CheckedDate.Trim(), "yyyy-MM-dd",
                    Globalization.CultureInfo.InvariantCulture,
                    Globalization.DateTimeStyles.None, d) Then
                Return "確認日は yyyy-MM-dd 形式で入力してください(例: 2026-12-18)。"
            End If
        End If
        Return ""
    End Function
End Class

Public Module LedgerStore
    Public ReadOnly Property DefaultPath As String
        Get
            Return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "HaishinBgmLicenseLedger", "ledger.json")
        End Get
    End Property

    Private Function Options() As JsonSerializerOptions
        Dim o As New JsonSerializerOptions With {.WriteIndented = True}
        o.Converters.Add(New JsonStringEnumConverter())
        Return o
    End Function

    Public Sub Save(filePath As String, tracks As IEnumerable(Of TrackEntry))
        Dim dir = Path.GetDirectoryName(filePath)
        If Not String.IsNullOrEmpty(dir) Then Directory.CreateDirectory(dir)
        Dim json = JsonSerializer.Serialize(tracks.ToList(), Options())
        ' 書き込み途中の破損を避けるため一時ファイル経由で置き換える。
        Dim tmp = filePath & ".tmp"
        File.WriteAllText(tmp, json, New UTF8Encoding(False))
        If File.Exists(filePath) Then File.Delete(filePath)
        File.Move(tmp, filePath)
    End Sub

    Public Function Load(filePath As String) As List(Of TrackEntry)
        If Not File.Exists(filePath) Then Return New List(Of TrackEntry)()
        Dim json = File.ReadAllText(filePath, Encoding.UTF8)
        If String.IsNullOrWhiteSpace(json) Then Return New List(Of TrackEntry)()
        Dim list = JsonSerializer.Deserialize(Of List(Of TrackEntry))(json, Options())
        Return If(list, New List(Of TrackEntry)())
    End Function
End Module

' プロジェクト(名前+選択した素材ID)のJSON保存/読み込み。
' 台帳(ledger.json)とは別ファイルにし、台帳の形式は変えない。
Public Module ProjectStore
    Public ReadOnly Property DefaultPath As String
        Get
            Return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "HaishinBgmLicenseLedger", "project.json")
        End Get
    End Property

    Private Function Options() As JsonSerializerOptions
        Dim o As New JsonSerializerOptions With {.WriteIndented = True}
        o.Converters.Add(New JsonStringEnumConverter())
        Return o
    End Function

    Public Sub Save(filePath As String, project As CreditProject)
        Dim dir = Path.GetDirectoryName(filePath)
        If Not String.IsNullOrEmpty(dir) Then Directory.CreateDirectory(dir)
        Dim json = JsonSerializer.Serialize(project, Options())
        Dim tmp = filePath & ".tmp"
        File.WriteAllText(tmp, json, New UTF8Encoding(False))
        If File.Exists(filePath) Then File.Delete(filePath)
        File.Move(tmp, filePath)
    End Sub

    Public Function Load(filePath As String) As CreditProject
        If Not File.Exists(filePath) Then Return Nothing
        Dim json = File.ReadAllText(filePath, Encoding.UTF8)
        If String.IsNullOrWhiteSpace(json) Then Return Nothing
        Return JsonSerializer.Deserialize(Of CreditProject)(json, Options())
    End Function
End Module
