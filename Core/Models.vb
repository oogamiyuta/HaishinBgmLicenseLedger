' 曲台帳のデータモデル。
' 利用条件は「配布元の条件を自分で確認して記録する」ための欄であり、
' 本ツールが利用可否を自動判定・保証するものではない。
' 未確認・要確認のままの曲は、画面とクレジット文の両方で要確認として示す。

Public Enum CommercialUse
    Unknown = 0      ' 未確認
    Allowed = 1      ' 商用可(記録)
    NotAllowed = 2   ' 商用不可(記録)
    NeedsCheck = 3   ' 要確認(条件付き等)
End Enum

Public Enum CreditRequirement
    Unknown = 0      ' 未確認
    Required = 1     ' クレジット必須
    [Optional] = 2   ' クレジット任意
    NotRequired = 3  ' クレジット不要
End Enum

' 素材カテゴリ。並び順がそのままプロジェクトクレジット文の見出し順になる。
' 旧データ(JSONにCategoryなし)は Bgm として読み込まれる(後方互換)。
Public Enum AssetCategory
    Bgm = 0          ' BGM
    SoundEffect = 1  ' 効果音
    ImageVideo = 2   ' 画像・動画素材
    Font = 3         ' フォント
    [Mod] = 4        ' MOD
    Other = 5        ' その他
End Enum

Public Class TrackEntry
    Public Property Id As String = Guid.NewGuid().ToString("N")
    Public Property Title As String = ""
    Public Property Author As String = ""
    Public Property SourceName As String = ""   ' 配布元(サイト名・素材集名など)
    Public Property SourceUrl As String = ""    ' 配布元URL・条件ページURL
    Public Property TermsMemo As String = ""    ' 利用条件メモ(確認した内容)
    Public Property Category As AssetCategory = AssetCategory.Bgm
    Public Property Commercial As CommercialUse = CommercialUse.Unknown
    Public Property Credit As CreditRequirement = CreditRequirement.Unknown
    Public Property CreditText As String = ""   ' 配布元指定のクレジット文(あれば優先)
    Public Property CheckedDate As String = ""  ' 条件を確認した日(yyyy-MM-dd)
    Public Property Notes As String = ""

    Public Function CloneEntry() As TrackEntry
        Return New TrackEntry With {
            .Id = Id, .Title = Title, .Author = Author,
            .SourceName = SourceName, .SourceUrl = SourceUrl,
            .TermsMemo = TermsMemo, .Category = Category, .Commercial = Commercial,
            .Credit = Credit, .CreditText = CreditText,
            .CheckedDate = CheckedDate, .Notes = Notes}
    End Function

    ' 要確認かどうか(未確認・要確認・確認日なし)。
    Public ReadOnly Property NeedsReview As Boolean
        Get
            Return Commercial = CommercialUse.Unknown OrElse
                   Commercial = CommercialUse.NeedsCheck OrElse
                   Credit = CreditRequirement.Unknown OrElse
                   String.IsNullOrWhiteSpace(CheckedDate)
        End Get
    End Property
End Class

Public Module TrackLabels
    Public Function CommercialLabel(value As CommercialUse) As String
        Select Case value
            Case CommercialUse.Allowed : Return "商用可"
            Case CommercialUse.NotAllowed : Return "商用不可"
            Case CommercialUse.NeedsCheck : Return "要確認"
            Case Else : Return "未確認"
        End Select
    End Function

    Public Function CreditLabel(value As CreditRequirement) As String
        Select Case value
            Case CreditRequirement.Required : Return "必須"
            Case CreditRequirement.Optional : Return "任意"
            Case CreditRequirement.NotRequired : Return "不要"
            Case Else : Return "未確認"
        End Select
    End Function

    Public Function ParseCommercial(text As String) As CommercialUse
        Select Case If(text, "").Trim()
            Case "商用可", "可", "Allowed" : Return CommercialUse.Allowed
            Case "商用不可", "不可", "NotAllowed" : Return CommercialUse.NotAllowed
            Case "要確認", "NeedsCheck" : Return CommercialUse.NeedsCheck
            Case Else : Return CommercialUse.Unknown
        End Select
    End Function

    Public Function ParseCredit(text As String) As CreditRequirement
        Select Case If(text, "").Trim()
            Case "必須", "Required" : Return CreditRequirement.Required
            Case "任意", "Optional" : Return CreditRequirement.Optional
            Case "不要", "NotRequired" : Return CreditRequirement.NotRequired
            Case Else : Return CreditRequirement.Unknown
        End Select
    End Function

    Public Function CategoryLabel(value As AssetCategory) As String
        Select Case value
            Case AssetCategory.Bgm : Return "BGM"
            Case AssetCategory.SoundEffect : Return "効果音"
            Case AssetCategory.ImageVideo : Return "画像・動画素材"
            Case AssetCategory.Font : Return "フォント"
            Case AssetCategory.[Mod] : Return "MOD"
            Case Else : Return "その他"
        End Select
    End Function

    Public Function ParseCategory(text As String) As AssetCategory
        Select Case If(text, "").Trim()
            Case "BGM", "Bgm" : Return AssetCategory.Bgm
            Case "効果音", "SoundEffect" : Return AssetCategory.SoundEffect
            Case "画像・動画素材", "画像", "動画素材", "ImageVideo" : Return AssetCategory.ImageVideo
            Case "フォント", "Font" : Return AssetCategory.Font
            Case "MOD", "Mod" : Return AssetCategory.[Mod]
            Case "その他", "Other" : Return AssetCategory.Other
            Case Else : Return AssetCategory.Bgm
        End Select
    End Function

    ' クレジット文の見出し順に並んだ全カテゴリ。
    Public Function CategoryOrder() As List(Of AssetCategory)
        Return New List(Of AssetCategory) From {
            AssetCategory.Bgm, AssetCategory.SoundEffect, AssetCategory.ImageVideo,
            AssetCategory.Font, AssetCategory.[Mod], AssetCategory.Other}
    End Function
End Module

' プロジェクト(動画・配信1本)単位の素材選択。
' 台帳全体ではなく、このプロジェクトで使った素材だけを選んで
' カテゴリ横断でクレジット文(YouTube概要欄文)を生成するための単位。
' エンディングロール文の書き出しは有料版の範囲で、ここには含めない。
Public Class CreditProject
    Public Property Id As String = Guid.NewGuid().ToString("N")
    Public Property Name As String = ""
    Public Property Notes As String = ""
    Public Property TrackIds As New List(Of String)()

    Public Function CloneProject() As CreditProject
        Return New CreditProject With {
            .Id = Id, .Name = Name, .Notes = Notes,
            .TrackIds = New List(Of String)(If(TrackIds, New List(Of String)()))}
    End Function

    Public Shared Function Validate(project As CreditProject) As String
        If project Is Nothing Then Return "プロジェクトがありません。"
        If String.IsNullOrWhiteSpace(project.Name) Then Return "プロジェクト名を入力してください。"
        Return ""
    End Function

    ' 選択されたIDに一致する素材を、台帳の並び順で返す(存在しないIDは無視)。
    Public Function SelectTracks(tracks As IEnumerable(Of TrackEntry)) As List(Of TrackEntry)
        Dim ids As New HashSet(Of String)(If(TrackIds, New List(Of String)()))
        Return tracks.Where(Function(t) ids.Contains(t.Id)).ToList()
    End Function
End Class
