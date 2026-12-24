' クレジット文の生成と、要確認事項の洗い出し。
' 生成文は「記録した条件に基づく下書き」であり、利用可否の判定ではない。
' 未確認・要確認の曲がある場合は、その旨を必ず併記する。

Public Module CreditGenerator

    Public Const Disclaimer As String =
        "※利用条件は各素材の配布元で必ず確認してください。本ツールは利用可否を判定・保証しません。要確認の素材は条件を確認してから使ってください。"

    ' 1件分のクレジット行。配布元指定文があればそれを優先する。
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
    ' 従来のBGM専用生成(後方互換)。
    Public Function Generate(tracks As IEnumerable(Of TrackEntry),
                             includeOptional As Boolean) As String
        Dim lines As New List(Of String) From {"【BGMクレジット】"}
        Dim targets = CreditTargets(tracks, includeOptional)
        If targets.Count = 0 Then
            lines.Add("(クレジット必須と記録された曲はありません)")
        Else
            For Each t In targets
                lines.Add(CreditLine(t))
            Next
        End If
        AppendReview(lines, tracks.ToList())
        Return String.Join(vbCrLf, lines)
    End Function

    ' プロジェクト単位・カテゴリ横断の概要欄文生成(無料版の範囲)。
    ' selectedTracks はプロジェクトで使う素材だけを渡すこと。
    ' BGM/効果音/画像・動画素材/フォント/MOD/その他 の順に見出しを付け、
    ' 素材のないカテゴリは見出しごと省略する。
    ' エンディングロール文の書き出しは有料版の範囲のためここでは生成しない。
    Public Function GenerateProjectCredit(project As CreditProject,
                                            selectedTracks As IEnumerable(Of TrackEntry),
                                            includeOptional As Boolean) As String
        Dim projectName = If(project Is Nothing, "", If(project.Name, "").Trim())
        Return GenerateProjectCredit(projectName, selectedTracks, includeOptional)
    End Function

    Public Function GenerateProjectCredit(projectName As String,
                                            selectedTracks As IEnumerable(Of TrackEntry),
                                            includeOptional As Boolean) As String
        Dim selected = If(selectedTracks, Enumerable.Empty(Of TrackEntry)()).ToList()
        Dim lines As New List(Of String) From {"【使用素材クレジット】"}
        If Not String.IsNullOrWhiteSpace(projectName) Then
            lines.Add($"プロジェクト: {projectName.Trim()}")
        End If
        Dim targets = CreditTargets(selected, includeOptional)
        If targets.Count = 0 Then
            lines.Add("(クレジット必須と記録された素材はありません)")
        Else
            For Each category In TrackLabels.CategoryOrder()
                Dim inCategory = targets.Where(Function(t) t.Category = category).ToList()
                If inCategory.Count = 0 Then Continue For
                lines.Add("")
                lines.Add($"■{TrackLabels.CategoryLabel(category)}")
                For Each t In inCategory
                    lines.Add(CreditLine(t))
                Next
            Next
        End If
        AppendReview(lines, selected)
        Return String.Join(vbCrLf, lines)
    End Function

    Private Function CreditTargets(tracks As IEnumerable(Of TrackEntry),
                                   includeOptional As Boolean) As List(Of TrackEntry)
        Return tracks.Where(Function(t) _
            t.Credit = CreditRequirement.Required OrElse
            (includeOptional AndAlso t.Credit = CreditRequirement.Optional)).ToList()
    End Function

    Private Sub AppendReview(lines As List(Of String),
                             tracks As List(Of TrackEntry))
        Dim review = tracks.Where(Function(t) t.NeedsReview).ToList()
        If review.Count = 0 Then Return
        lines.Add("")
        lines.Add($"※要確認: 次の{review.Count}件は利用条件が未確認・要確認です。配布元で確認してから使ってください。")
        For Each t In review
            lines.Add($"- 「{t.Title.Trim()}」({TrackLabels.CategoryLabel(t.Category)} / 商用: {TrackLabels.CommercialLabel(t.Commercial)} / クレジット: {TrackLabels.CreditLabel(t.Credit)})")
        Next
    End Sub

    ' 素材ごとの要確認・警告一覧(画面表示・レポート用)。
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
