' クレジット文の生成と、要確認事項の洗い出し。
' 生成文は「記録した条件に基づく下書き」であり、利用可否の判定ではない。
' 未確認・要確認の曲がある場合は、その旨を必ず併記する。

Public Module CreditGenerator

Public Const Disclaimer As String =
"※利用条件は各曲の配布元で必ず確認してください。本ツールは利用可否を判定・保証しません。要確認の曲は条件を確認してから使ってください。"

' 1曲分のクレジット行。配布元指定文があればそれを優先する。
Public Function CreditLine(track As TrackEntry) As String
If Not String.IsNullOrWhiteSpace(track.CreditText) Then
Return track.CreditText.Trim()
End If
Dim line = $"「{track.Title.Trim()}」"
If Not String.IsNullOrWhiteSpace(track.Author) Then
line &= $" {track.Author.Trim()}"
End If
If Not String.IsNullOrWhiteSpace(track.SourceName) Then
line &= $" ({track.SourceName.Trim()})"
End If
If Not String.IsNullOrWhiteSpace(track.SourceUrl) Then
line &= $" {track.SourceUrl.Trim()}"
End If
Return line
End Function

' クレジット必須の曲(任意は includeOptional=True のとき)で文を作る。
Public Function Generate(tracks As IEnumerable(Of TrackEntry),
includeOptional As Boolean) As String
Dim lines As New List(Of String) From {"【BGMクレジット】"}
Dim targets = tracks.Where(Function(t) _
t.Credit = CreditRequirement.Required OrElse
(includeOptional AndAlso t.Credit = CreditRequirement.Optional)).ToList()
If targets.Count = 0 Then
lines.Add("(クレジット必須と記録された曲はありません)")
Else
For Each t In targets
lines.Add(CreditLine(t))
Next
End If
Dim review = tracks.Where(Function(t) t.NeedsReview).ToList()
If review.Count > 0 Then
lines.Add("")
lines.Add($"※要確認: 次の{review.Count}曲は利用条件が未確認・要確認です。配布元で確認してから使ってください。")
For Each t In review
lines.Add($"- 「{t.Title.Trim()}」(商用: {TrackLabels.CommercialLabel(t.Commercial)} / クレジット: {TrackLabels.CreditLabel(t.Credit)})")
Next
End If
Return String.Join(vbCrLf, lines)
End Function

' 曲ごとの要確認・警告一覧(画面表示・レポート用)。
Public Function ReviewWarnings(tracks As IEnumerable(Of TrackEntry)) As List(Of String)
Dim result As New List(Of String)
For Each t In tracks
If t.Commercial = CommercialUse.Unknown Then
result.Add($"要確認: 「{t.Title}」の商用可否が未確認です。")
ElseIf t.Commercial = CommercialUse.NeedsCheck Then
result.Add($"要確認: 「{t.Title}」の商用条件は条件付き等で要確認と記録されています。")
ElseIf t.Commercial = CommercialUse.NotAllowed Then
result.Add($"注意: 「{t.Title}」は商用不可と記録されています。収益化配信等では使わないでください(要確認)。")
End If
If t.Credit = CreditRequirement.Unknown Then
result.Add($"要確認: 「{t.Title}」のクレジット要否が未確認です。")
End If
If String.IsNullOrWhiteSpace(t.CheckedDate) Then
result.Add($"要確認: 「{t.Title}」の条件確認日が記録されていません。")
End If
If String.IsNullOrWhiteSpace(t.SourceName) AndAlso String.IsNullOrWhiteSpace(t.SourceUrl) Then
result.Add($"要確認: 「{t.Title}」の配布元が記録されていません。")
End If
Next
Return result
End Function
End Module
