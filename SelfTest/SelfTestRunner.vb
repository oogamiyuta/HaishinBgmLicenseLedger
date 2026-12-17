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
        ' 生成サンプルも残す(目視確認用、ダミーのみ)
        File.WriteAllText(Path.Combine(outputDir, "sample-credit.txt"),
                          credit & vbCrLf & vbCrLf & CreditGenerator.Disclaimer,
                          New UTF8Encoding(False))
    End Sub
End Module
