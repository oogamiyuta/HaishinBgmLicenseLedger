' 無料版/有料版の出し分け(無料版ビルド)。
' 無料版: 曲台帳(曲名/作者/配布元/利用条件/クレジット要否)+クレジット文生成+コピー。
' 有料版(BOOTHで販売): 配信回ごとの使用記録、条件チェック警告、
' CSV入出力、レポート出力。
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
End Module
