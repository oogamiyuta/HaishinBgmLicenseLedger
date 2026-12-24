' 無料版/有料版の出し分け(無料版ビルド)。
' 無料版: 曲台帳(曲名/作者/配布元/利用条件/クレジット要否/カテゴリ)+クレジット文生成+コピー
' +プロジェクト単位の素材選択とカテゴリ横断の概要欄文生成。
' 有料版(BOOTHで販売): 配信回ごとの使用記録、条件チェック警告、
' CSV入出力、レポート出力、エンディングロール文の書き出し。
' 有料版の実装はこのリポジトリには含まれず、無料版では案内表示のみ行う。
' 版はビルドで固定され、実行時の切替はない。

Public Enum Edition
    Free = 0
    Pro = 1
End Enum

Public Module EditionGate
    Public ReadOnly Property Current As Edition
        Get
            Return Edition.Free
        End Get
    End Property

    Public ReadOnly Property IsPro As Boolean
        Get
            Return False
        End Get
    End Property

    Public ReadOnly Property DisplayName As String
        Get
            Return "無料版"
        End Get
    End Property

    Public ReadOnly Property CanSessionLog As Boolean
        Get
            Return False
        End Get
    End Property

    Public ReadOnly Property CanCsvImportExport As Boolean
        Get
            Return False
        End Get
    End Property

    Public ReadOnly Property CanReport As Boolean
        Get
            Return False
        End Get
    End Property

    ' プロジェクト単位の素材選択+カテゴリ横断の概要欄文生成は無料版の範囲。
    ' エンディングロール文の書き出しは有料版の範囲(無料版では生成しない)。
    Public ReadOnly Property CanProjectCredit As Boolean
        Get
            Return True
        End Get
    End Property

    Public ReadOnly Property CanEndingRollExport As Boolean
        Get
            Return False
        End Get
    End Property
End Module
