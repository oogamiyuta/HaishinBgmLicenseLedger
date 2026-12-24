' 動作確認用のダミーデータ。実在の曲・作者・配布元ではない。

Public Module SampleData
    Public Function CreateTracks() As List(Of TrackEntry)
        Return New List(Of TrackEntry) From {
            New TrackEntry With {
                .Id = "sample000000000000000000000001",
                .Title = "あさのカフェ(サンプル曲)",
                .Author = "サンプル作曲者A",
                .SourceName = "サンプル素材サイト",
                .SourceUrl = "https://example.invalid/sample-cafe",
                .TermsMemo = "商用可・クレジット必須と記録した例(ダミー)",
                .Category = AssetCategory.Bgm,
                .Commercial = CommercialUse.Allowed,
                .Credit = CreditRequirement.Required,
                .CreditText = "",
                .CheckedDate = "2026-12-01",
                .Notes = "待機画面用"},
            New TrackEntry With {
                .Id = "sample000000000000000000000002",
                .Title = "ゆうやけドライブ(サンプル曲)",
                .Author = "サンプル作曲者B",
                .SourceName = "サンプル素材集Vol.1",
                .SourceUrl = "https://example.invalid/sample-drive",
                .TermsMemo = "商用可・クレジット任意と記録した例(ダミー)",
                .Category = AssetCategory.Bgm,
                .Commercial = CommercialUse.Allowed,
                .Credit = CreditRequirement.Optional,
                .CreditText = "BGM: ゆうやけドライブ / サンプル作曲者B",
                .CheckedDate = "2026-12-01",
                .Notes = "雑談用"},
            New TrackEntry With {
                .Id = "sample000000000000000000000003",
                .Title = "ほしぞらワルツ(サンプル曲)",
                .Author = "サンプル作曲者C",
                .SourceName = "",
                .SourceUrl = "",
                .TermsMemo = "",
                .Category = AssetCategory.[Mod],
                .Commercial = CommercialUse.Unknown,
                .Credit = CreditRequirement.Unknown,
                .CreditText = "",
                .CheckedDate = "",
                .Notes = "条件未確認の例"},
            New TrackEntry With {
                .Id = "sample000000000000000000000004",
                .Title = "まちのざわめき(サンプル曲)",
                .Author = "サンプル作曲者D",
                .SourceName = "サンプル素材サイト",
                .SourceUrl = "https://example.invalid/sample-town",
                .TermsMemo = "非商用のみと記録した例(ダミー)",
                .Category = AssetCategory.SoundEffect,
                .Commercial = CommercialUse.NotAllowed,
                .Credit = CreditRequirement.Required,
                .CreditText = "",
                .CheckedDate = "2026-11-15",
                .Notes = "収益化なし配信のみ"}
        }
    End Function

    ' サンプルプロジェクト: サンプル素材全件を選択した例(ダミー)。
    Public Function CreateProject() As CreditProject
        Dim project As New CreditProject With {
            .Id = "sampleproject00000000000000001",
            .Name = "サンプル動画プロジェクト",
            .Notes = "ダミーのプロジェクトです。"}
        For Each t In CreateTracks()
            project.TrackIds.Add(t.Id)
        Next
        Return project
    End Function
End Module
