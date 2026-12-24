Imports System.IO
Imports System.Text

' 自動検証(selftest)。ダミーデータのみを使い、実ファイルには触れない。
' 結果は selftest-report.txt に書き、全合格で終了コード0。

Public Module SelfTestRunner
    Private _lines As List(Of String)
    Private _passed As Integer
    Private _failed As Integer

    Private Sub Check(name As String, condition As Boolean, detail As String)
        If condition Then
            _passed += 1
            _lines.Add($"PASS {name}")
        Else
            _failed += 1
            _lines.Add($"FAIL {name}: {detail}")
        End If
    End Sub

    Public Function Run(outputDir As String) As Integer
        _lines = New List(Of String)
        _passed = 0
        _failed = 0
        Try
            RunChecks(outputDir)
        Catch ex As Exception
            _failed += 1
            _lines.Add("FAIL 例外: " & ex.ToString())
        End Try
        _lines.Add($"RESULT {_passed}/{_passed + _failed} passed")
        Directory.CreateDirectory(outputDir)
        File.WriteAllLines(Path.Combine(outputDir, "selftest-report.txt"),
                           _lines, New UTF8Encoding(False))
        Return If(_failed = 0, 0, 1)
    End Function

    Private Sub RunChecks(outputDir As String)
        Dim tracks = SampleData.CreateTracks()

        ' 1. クレジット必須の曲が生成文に入る
        Dim credit = CreditGenerator.Generate(tracks, True)
        Check("クレジット必須曲を含む", credit.StartsWith("【BGMクレジット】") AndAlso credit.Contains("あさのカフェ"), credit)
        ' 2. 指定クレジット文が優先される
        Check("指定クレジット文を優先",
              credit.Contains("BGM: ゆうやけドライブ / サンプル作曲者B"), credit)
        ' 3. 任意曲は includeOptional=False で入らない
        Dim requiredOnly = CreditGenerator.Generate(tracks, False)
        Check("任意曲の除外", Not requiredOnly.Contains("ゆうやけドライブ"), requiredOnly)
        ' 4. 未確認曲は要確認として併記される(自動断定しない)
        Check("未確認曲の要確認併記",
              credit.Contains("要確認") AndAlso credit.Contains("ほしぞらワルツ"), credit)
        ' 5. 商用不可の警告が出る
        Dim warnings = CreditGenerator.ReviewWarnings(tracks)
        Check("商用不可の警告",
              warnings.Any(Function(w) w.Contains("まちのざわめき") AndAlso w.Contains("商用不可")),
              String.Join(" / ", warnings))
        ' 6. クレジット行の組み立て(曲名・作者・配布元)
        Dim line = CreditGenerator.CreditLine(tracks(0))
        Check("クレジット行の形式",
              line.StartsWith("「あさのカフェ(サンプル曲)」 サンプル作曲者A (サンプル素材サイト)"), line)
        ' 7. 台帳: 追加と検索
        Dim ledger As New TrackLedger()
        ledger.ReplaceAll(tracks)
        Dim addErr = ledger.Add(New TrackEntry With {.Title = "テスト曲(ダミー)"})
        Check("曲の追加", addErr = "" AndAlso ledger.Tracks.Count = 5, addErr)
        Check("検索", ledger.Search("カフェ").Count = 1 AndAlso
                      ledger.Search("サンプル作曲者B").Count = 1, "")
        ' 8. 曲名なしは拒否
        Check("曲名必須", ledger.Add(New TrackEntry()) <> "", "")
        ' 9. 確認日の形式チェック
        Check("確認日の形式",
              ledger.Add(New TrackEntry With {.Title = "x", .CheckedDate = "2026/12/18"}) <> "", "")
        ' 10. 削除と元に戻す
        Dim targetId = ledger.Tracks(0).Id
        Dim removed = ledger.RemoveById(targetId)
        Dim afterRemove = ledger.Tracks.Count
        Dim undone = ledger.UndoRemove()
        Check("削除と元に戻す",
              removed AndAlso afterRemove = 4 AndAlso undone AndAlso
              ledger.Tracks.Count = 5 AndAlso ledger.Tracks(0).Id = targetId, "")
        ' 11. JSON保存/読み込みの往復(ダミーの一時ファイルのみ)
        Dim tmpDir = Path.Combine(outputDir, "dummy")
        Directory.CreateDirectory(tmpDir)
        Dim filePath = IO.Path.Combine(tmpDir, "ledger.json")
        LedgerStore.Save(filePath, ledger.Tracks)
        Dim loaded = LedgerStore.Load(filePath)
        Check("JSON往復",
              loaded.Count = ledger.Tracks.Count AndAlso
              loaded(0).Title = ledger.Tracks(0).Title AndAlso
              loaded(0).Commercial = CommercialUse.Allowed AndAlso
              loaded(0).Credit = CreditRequirement.Required, "")
        ' 12. 存在しないファイルは空として読める
        Check("未保存台帳は空",
              LedgerStore.Load(IO.Path.Combine(tmpDir, "none.json")).Count = 0, "")
        ' 13. ラベルの往復
        Check("ラベル往復",
              TrackLabels.ParseCommercial(TrackLabels.CommercialLabel(CommercialUse.NeedsCheck)) = CommercialUse.NeedsCheck AndAlso
              TrackLabels.ParseCredit(TrackLabels.CreditLabel(CreditRequirement.Optional)) = CreditRequirement.Optional, "")
        ' 14. 版の出し分け(無料版では有料機能が無効)
        Check("無料版ゲート",
              EditionGate.Current = Edition.Free AndAlso Not EditionGate.CanSessionLog AndAlso
              Not EditionGate.CanCsvImportExport AndAlso Not EditionGate.CanReport, "")

        ' 15. カテゴリラベルの往復
        Check("カテゴリラベル往復",
              TrackLabels.ParseCategory(TrackLabels.CategoryLabel(AssetCategory.SoundEffect)) = AssetCategory.SoundEffect AndAlso
              TrackLabels.ParseCategory(TrackLabels.CategoryLabel(AssetCategory.ImageVideo)) = AssetCategory.ImageVideo AndAlso
              TrackLabels.ParseCategory(TrackLabels.CategoryLabel(AssetCategory.Font)) = AssetCategory.Font AndAlso
              TrackLabels.ParseCategory(TrackLabels.CategoryLabel(AssetCategory.[Mod])) = AssetCategory.[Mod], "")
        ' 16. プロジェクト単位・カテゴリ横断の概要欄文生成
        Dim pBgm As New TrackEntry With {.Id = "p1", .Title = "プロジェクトBGM(ダミー)", .Author = "作者P1",
            .SourceName = "配布元P", .Category = AssetCategory.Bgm, .Commercial = CommercialUse.Allowed,
            .Credit = CreditRequirement.Required, .CheckedDate = "2026-12-01"}
        Dim pSe As New TrackEntry With {.Id = "p2", .Title = "決定音(ダミー)", .Author = "作者P2",
            .SourceName = "配布元P", .Category = AssetCategory.SoundEffect, .Commercial = CommercialUse.Allowed,
            .Credit = CreditRequirement.Optional, .CheckedDate = "2026-12-01"}
        Dim pFont As New TrackEntry With {.Id = "p3", .Title = "サンプルフォント(ダミー)", .Author = "作者P3",
            .SourceName = "配布元P", .Category = AssetCategory.Font, .Commercial = CommercialUse.Allowed,
            .Credit = CreditRequirement.Required, .CheckedDate = "2026-12-01"}
        Dim pMod As New TrackEntry With {.Id = "p4", .Title = "サンプルMOD(ダミー)", .Author = "作者P4",
            .SourceName = "配布元P", .Category = AssetCategory.[Mod], .Commercial = CommercialUse.Unknown,
            .Credit = CreditRequirement.Required, .CheckedDate = ""}
        Dim pImg As New TrackEntry With {.Id = "p5", .Title = "表記不要素材(ダミー)", .Author = "作者P5",
            .SourceName = "配布元P", .Category = AssetCategory.ImageVideo, .Commercial = CommercialUse.Allowed,
            .Credit = CreditRequirement.NotRequired, .CheckedDate = "2026-12-01"}
        Dim pUnselected As New TrackEntry With {.Id = "p6", .Title = "未選択BGM(ダミー)", .Author = "作者P6",
            .SourceName = "配布元P", .Category = AssetCategory.Bgm, .Commercial = CommercialUse.Allowed,
            .Credit = CreditRequirement.Required, .CheckedDate = "2026-12-01"}
        Dim allAssets As New List(Of TrackEntry) From {pBgm, pSe, pFont, pMod, pImg, pUnselected}
        Dim project As New CreditProject With {.Name = "テスト動画プロジェクト(ダミー)"}
        project.TrackIds.AddRange(New String() {"p1", "p2", "p3", "p4", "p5"})
        Dim selected = project.SelectTracks(allAssets)
        Check("プロジェクト選択は未選択素材を含まない",
              selected.Count = 5 AndAlso Not selected.Contains(pUnselected), "")
        Dim projectCredit = CreditGenerator.GenerateProjectCredit(project, selected, True)
        Check("プロジェクト概要欄文の見出しと収録",
              projectCredit.StartsWith("【使用素材クレジット】") AndAlso
              projectCredit.Contains("プロジェクト: テスト動画プロジェクト(ダミー)") AndAlso
              projectCredit.Contains("■BGM") AndAlso projectCredit.Contains("■効果音") AndAlso
              projectCredit.Contains("■フォント") AndAlso projectCredit.Contains("■MOD") AndAlso
              projectCredit.Contains("プロジェクトBGM(ダミー)") AndAlso
              projectCredit.Contains("サンプルフォント(ダミー)"), projectCredit)
        Check("プロジェクト概要欄文の除外(表記不要・未選択)",
              Not projectCredit.Contains("表記不要素材") AndAlso
              Not projectCredit.Contains("未選択BGM") AndAlso
              Not projectCredit.Contains("■画像・動画素材"), projectCredit)
        Check("プロジェクト概要欄文のカテゴリ順",
              projectCredit.IndexOf("■BGM") < projectCredit.IndexOf("■効果音") AndAlso
              projectCredit.IndexOf("■効果音") < projectCredit.IndexOf("■フォント") AndAlso
              projectCredit.IndexOf("■フォント") < projectCredit.IndexOf("■MOD"), projectCredit)
        ' 17. 任意素材は includeOptional=False でプロジェクト文からも外れる
        Dim projectRequiredOnly = CreditGenerator.GenerateProjectCredit(project, selected, False)
        Check("プロジェクト任意素材の除外",
              Not projectRequiredOnly.Contains("決定音") AndAlso
              projectRequiredOnly.Contains("プロジェクトBGM(ダミー)"), projectRequiredOnly)
        ' 18. 未確認素材(MOD)はプロジェクト文でも要確認として併記される
        Check("プロジェクト未確認素材の要確認併記",
              projectCredit.Contains("要確認") AndAlso projectCredit.Contains("サンプルMOD(ダミー)"), projectCredit)
        ' 19. プロジェクトのJSON保存/読み込みの往復
        Dim projectPath = IO.Path.Combine(tmpDir, "project.json")
        ProjectStore.Save(projectPath, project)
        Dim loadedProject = ProjectStore.Load(projectPath)
        Check("プロジェクトJSON往復",
              loadedProject IsNot Nothing AndAlso loadedProject.Name = project.Name AndAlso
              loadedProject.TrackIds.Count = 5 AndAlso loadedProject.TrackIds(2) = "p3", "")
        Check("未保存プロジェクトはNothing",
              ProjectStore.Load(IO.Path.Combine(tmpDir, "no-project.json")) Is Nothing, "")
        ' 20. 無料版ゲート: プロジェクト概要欄文は可、エンディングロール書き出しは不可
        Check("無料版プロジェクト範囲",
              EditionGate.CanProjectCredit AndAlso Not EditionGate.CanEndingRollExport, "")
        ' 21. サンプルプロジェクトからカテゴリ横断文が生成できる
        Dim sampleProject = SampleData.CreateProject()
        Dim sampleProjectCredit = CreditGenerator.GenerateProjectCredit(
            sampleProject, sampleProject.SelectTracks(SampleData.CreateTracks()), True)
        Check("サンプルプロジェクト生成",
              sampleProjectCredit.Contains("■BGM") AndAlso
              sampleProjectCredit.Contains("■効果音") AndAlso
              sampleProjectCredit.Contains("要確認") AndAlso
              sampleProjectCredit.Contains("ほしぞらワルツ"), sampleProjectCredit)
        File.WriteAllText(Path.Combine(outputDir, "sample-project-credit.txt"),
                          sampleProjectCredit & vbCrLf & vbCrLf & CreditGenerator.Disclaimer,
                          New UTF8Encoding(False))

        ' 生成サンプルも残す(目視確認用、ダミーのみ)
        File.WriteAllText(Path.Combine(outputDir, "sample-credit.txt"),
                          credit & vbCrLf & vbCrLf & CreditGenerator.Disclaimer,
                          New UTF8Encoding(False))
    End Sub
End Module
