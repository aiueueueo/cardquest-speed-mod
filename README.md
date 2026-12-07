# Card Quest 倍速MOD（Card Quest Speed）

[![Release](https://img.shields.io/github/v/release/aiueueueo/cardquest-speed-mod)](https://github.com/aiueueueo/cardquest-speed-mod/releases)
[![License](https://img.shields.io/github/license/aiueueueo/cardquest-speed-mod)](LICENSE)

Windows（Steam）版『Card Quest』の戦闘・アニメーション・テキスト表示などの演出をまとめて高速化する、**非公式**の BepInEx 5 用プラグインです。

> [!IMPORTANT]
> 本MODは個人制作の**非公式MOD**であり、『Card Quest』の開発元・販売元とは一切関係ありません。導入・利用は自己責任で行い、**導入前にセーブデータをバックアップすることを強く推奨します。**

---

## 主な機能

- **ゲーム全体の倍速化**：戦闘演出、敵ターン、カード使用、アニメーション、テキスト表示の待ち時間を 1〜8 倍の範囲でまとめて速くします。
- **プレイ中のワンキー切替**：`F6` キー（変更可能）でいつでも倍率を切り替えられます。選んだ倍率は自動保存され、次回起動時も維持されます。
- **倍速時の操作感の補正**：倍速中でもカードのクリック判定、クリックでのテキストスキップ、一時停止からの復帰が等速時と同じ感覚で動くよう調整しています。
- **ゲーム更新時の安全停止**：ゲームのアップデートで内部構造が変わった場合はMODが自動で無効化され、等速のままゲームを続行できます。

---

## 動作環境・前提条件

- **対象ゲーム**：Card Quest（Windows / Steam 版）
  - 動作確認済みビルド：`20329684`（確認日：2026-12-06、MOD v1.0.0）
- **前提ツール**：[BepInEx 5](https://github.com/BepInEx/BepInEx/releases)（Windows x64 版、5.4.x 系）
  - 動作確認済み BepInEx バージョン：`5.4.23.2`
- **対応 OS**：Windows（64bit）
  - macOS / Linux / Steam Deck（Proton）環境での動作は未確認です。

---

## 導入方法

### 0. セーブデータのバックアップ（推奨）

MOD 導入前に、現在のセーブデータを別の場所へコピーしてバックアップしておくことをおすすめします。

- セーブデータの場所：`%USERPROFILE%\AppData\LocalLow\WinterSpring Games\Card Quest`（中の `SaveFile.json` など）

### 1. インストール手順

1. 『Card Quest』を終了します。
2. [BepInEx 5（Windows x64）](https://github.com/BepInEx/BepInEx/releases) がゲームフォルダに導入済みであることを確認します。
   - BepInEx を初めて導入する場合は、導入後に一度ゲームを起動して終了し、`BepInEx/plugins` フォルダが生成されることを確認してください。
3. [Releases ページ](https://github.com/aiueueueo/cardquest-speed-mod/releases) から最新版の配布ファイル（`CardQuest.Speed-v1.0.0.zip`）をダウンロードして展開します。
4. 展開した `CardQuest.Speed` フォルダ（中に `CardQuest.Speed.dll` が入っている状態）を、ゲームフォルダ内の `BepInEx/plugins/` に配置します。

#### 正しいフォルダ構成

```text
Card Quest/
├── Card Quest.exe
└── BepInEx/
    ├── config/
    │   └── aiue.cardquest.speed.cfg   ← 初回起動後に自動生成されます
    ├── plugins/
    │   └── CardQuest.Speed/
    │       └── CardQuest.Speed.dll
    └── LogOutput.log
```

### 2. 導入の確認

ゲームを起動して `F6` キーを押し、画面左上に `Speed x3`（または `Speed x1` / `Speed x2`）と表示されれば導入完了です。
また、`BepInEx/LogOutput.log` に `Card Quest Speed loaded` と記録されます。

### アップデート方法

ゲームを終了した状態で、新しいバージョンの `CardQuest.Speed.dll` で既存のファイルを上書きしてください。設定ファイル（`BepInEx/config/aiue.cardquest.speed.cfg`）はそのまま引き継がれます。

### アンインストール方法

1. ゲームを終了します。
2. `BepInEx/plugins/CardQuest.Speed` フォルダを削除します。
3. 設定ファイルも残さない場合は、`BepInEx/config/aiue.cardquest.speed.cfg` を削除します。

---

## 使い方・設定

### 基本操作

- **`F6` キー**：設定した倍率を順に切り替えます（初期設定では `1倍` → `2倍` → `3倍`）。
- 切り替えると画面左上に `Speed x2` のように 2 秒間表示されます。
- 一時停止メニューを開いている間に切り替えた場合は、一時停止のままで、再開したときに新しい倍率が反映されます。

### 設定のカスタマイズ

初回起動後に `BepInEx/config/aiue.cardquest.speed.cfg` が自動生成されます。**ゲームを終了した状態で**テキストエディタで編集し、再起動すると反映されます。

| 設定項目 | セクション | 初期値 | 説明 |
| --- | --- | --- | --- |
| `Speed` | `General` | `2` | 起動時の倍率（`1`〜`8`）。ゲーム内で切り替えると自動で上書き保存されます |
| `SpeedSteps` | `General` | `1,2,3` | 切り替えキーで巡回する倍率の候補（カンマ区切り、`1`〜`8`） |
| `CycleKey` | `Keyboard` | `F6` | 倍率を切り替えるキー（Unity の `KeyCode` 名で指定。例：`F7`, `Tab`, `KeypadPlus`） |

#### `SpeedSteps` の記述ルールと例

- 例：`SpeedSteps = 1, 1.5, 2, 3`（小数はピリオド `.` で指定）
- 書いた順によらず小さい順に巡回し、重複は自動で 1 つにまとめられます。
- `1`〜`8` の範囲外や読み取れない値は無視され、起動時に `BepInEx/LogOutput.log` へ警告が出ます。すべての値が無効な場合は初期値の `1,2,3` が使われます。

---

## 他MODとの互換性

- **競合の可能性があるMOD**：同じくゲーム速度（`Time.timeScale`）を変更する MOD とは競合する可能性があります。

---

## 注意点・既知の制限

- **セーブデータへの影響**：セーブデータの構造は変更しません。MOD を外してもそのままプレイできます。
- **Steam 実績への影響**：実機プレイで、本 MOD を導入した状態でも実績が解除されることを確認しています。
- **実際の速さについて**：フレーム単位で進む処理があるため、体感や実測の速さは設定倍率よりやや遅くなります（自動検証での目安：2倍設定で約 1.85 倍、3倍設定で約 2.5 倍）。
- **ゲーム更新時の動作**：ゲームのアップデートにより内部処理が変わった場合、誤動作を防ぐため MOD は自動で無効化され、等速のまま動きます。

---

## トラブルシューティング

### `F6` を押しても反応しない／倍速にならない

1. `BepInEx/LogOutput.log` が生成されているか確認してください。生成されていない場合は BepInEx 5 の導入が完了していません。
2. `CardQuest.Speed.dll` が `BepInEx/plugins/CardQuest.Speed/` に置かれているか確認してください。
3. `BepInEx/LogOutput.log` 内に `Card Quest Speed` に関するエラーが出ていないか確認してください。

### 左上に `Speed MOD disabled (see LogOutput.log)` と表示される

ゲームのアップデート等により、MOD が参照している内部処理が見つからなくなったため安全に停止しています。
[Releases ページ](https://github.com/aiueueueo/cardquest-speed-mod/releases) に最新版が出ていないか確認し、未対応であれば `BepInEx/LogOutput.log` を添えて不具合報告をお願いします。

### 設定した倍率に切り替わらない

- 設定ファイルは**ゲームを終了してから**保存し、再起動してください。
- `SpeedSteps` に `1`〜`8` の範囲外の値や、カンマ以外の区切り文字（`;` など）が含まれていると無視されます。`BepInEx/LogOutput.log` の警告行を確認してください。

---

## 不具合報告・フィードバック

不具合の報告や要望は [GitHub Issues](https://github.com/aiueueueo/cardquest-speed-mod/issues) までお願いします。

不具合を報告する際は、以下の情報を添えていただけると調査がスムーズです。

- MOD のバージョン（例：`1.0.0`）
- ゲームのバージョン／Steam ビルド番号
- BepInEx のバージョン
- 併用している他の MOD
- 起きている現象と再現手順（どの画面・操作で起きたか）
- `BepInEx/LogOutput.log` の内容（全文、または関連箇所）

> [!NOTE]
> 個人で制作・管理しているため、ゲームのアップデートへの追従やお問い合わせへの返信にはお時間をいただく場合があります。

---

## 更新履歴

詳しい変更内容は [Releases](https://github.com/aiueueueo/cardquest-speed-mod/releases) をご覧ください。

- **v1.0.0**（2026-12-06）：初回公開

---

## 利用条件・再配布・免責事項

- **免責事項**：本MODの使用によって生じたセーブデータの破損やその他の損害について、制作者は責任を負いかねます。
- **動画・配信での使用**：許可不要で使用できます。概要欄へのリンク記載も任意です。
- **再配布・転載・MODパックへの同梱**：MIT License の範囲内で行えます。ただし、古い版の流通や導入トラブルを防ぐため、紹介・案内の際はなるべく本リポジトリの [Releases](https://github.com/aiueueueo/cardquest-speed-mod/releases) へのリンクをご案内いただけると助かります。
- **権利者からの要請**：ゲームの権利者より公開停止等の要請があった場合は、速やかに公開を停止します。

---

## ライセンス

MIT License のもとで公開しています。詳細は [LICENSE](LICENSE) をご覧ください。

---

## クレジット・謝辞

- **『Card Quest』** の著作権および権利は開発元・販売元（WinterSpring Games）に帰属します。
- 本MODは以下のライブラリ・ツールを使用しています。
  - [BepInEx](https://github.com/BepInEx/BepInEx)
  - [Harmony](https://github.com/pardeike/Harmony)

---

## ソースからのビルド（開発者向け）

- **必要な環境**：.NET SDK 8 以上、BepInEx 5 導入済みの『Card Quest』

```powershell
dotnet build src/CardQuest.Speed/CardQuest.Speed.csproj -c Release "-p:GameDirectory=<Card Quest のインストールフォルダ>"
```

ビルドすると `src/CardQuest.Speed/bin/Release/netstandard2.1/CardQuest.Speed.dll` が生成されます。
