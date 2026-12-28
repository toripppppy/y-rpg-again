# CLAUDE.md

このファイルは、Claude Code (claude.ai/code) がこのリポジトリで作業するときの手引きです。

Unity **2021.3.20f1** で作られた、見下ろし型の2DストーリーRPGです。会話、ストーリー進行、バトルの流れは [Fungus](https://github.com/snozbot/fungus) で動いており、ライブラリ本体は `Assets/Fungus` に同梱しています。コードのコメント、コミットメッセージ、ゲーム内テキストは日本語です。

## コマンド

```sh
UNITY=/Applications/Unity/Hub/Editor/2021.3.20f1/Unity.app/Contents/MacOS/Unity

# コンパイル確認: ログの "error CS" を探す
"$UNITY" -batchmode -nographics -quit -projectPath "$PWD" -logFile Logs/compile.log

# テスト実行（-quit は付けない。テスト前に終了することがある）
"$UNITY" -batchmode -nographics -projectPath "$PWD" -runTests -testPlatform EditMode \
  -testResults "$PWD/Logs/editmode.xml" -logFile Logs/test.log

# テストを1つだけ実行するときは、次を追加する
#   -testFilter "クラス名.メソッド名"
```

| 終了コード | コンパイル確認   | テスト実行           |
| ---------- | ---------------- | -------------------- |
| 0          | 成功             | すべて成功           |
| 1          | コンパイルエラー | -                    |
| 2          | -                | 失敗したテストがある |

lintの設定とビルド用スクリプトはまだありません。

## テスト

```sh
scripts/test.sh                      # コンパイルと全テスト。結果の要約を表示し、成功なら0を返す
scripts/test.sh SaveCheckpointTests  # クラス名やテスト名で絞り込む
```

テストは `Assets/Editor/Tests/` にあります。

- 単体テスト: 計算や書式解析など、C#だけで完結する処理
- `GameSceneTests`: `Game.unity` の設定ミス（メッセージの受け手、Fungusから呼ぶメソッド、アイテムIDなど）
- `GameLaunchTests`: 実際にゲームを起動し、数秒間エラーが出ないこと
- `GameSaveTests`: 実際に起動し、待機中・会話中・戦闘中のセーブとロードで状態が戻ること。主な出来事を実際に進め、その後のセーブとロードで見た目が変わらないこと

守ること:

- **`Assets/Scripts` にasmdefを追加しない。** Fungusの `InvokeMethod` は、呼び出し先の型を `Assembly-CSharp` というアセンブリ名込みでシーンに保存しています。アセンブリ名が変わると、呼び出し先が見つからなくなります。テストは `Assets/Editor` 以下にあれば、asmdefなしでゲームのスクリプトを参照できます。
- 保留（`Ignore`）のテストは、修正するか未決定の不具合候補です。直したら保留を外してください。テストを通すために期待値を緩めないでください。
- セーブファイルと `PlayerPrefs` は、手元で遊ぶゲームと共有されます。ゲームを起動するテストでは、再生の前に `TestSaves.Use()`、終わりに `TestSaves.Release()` を呼び、保存先を一時フォルダに差し替えてください。

## サブエージェント

`.claude/agents/` にあります。どれも調査と助言だけを行い、実装、`/test` の実行、最終判断はメインのClaudeが担います。

- `ddd-advisor`: 着手前に、責務の置き場所を決めるとき
- `scene-investigator`: メソッドやフィールドなどの改名・削除・移動の前に、シーンからの参照を調べるとき
- `reviewer`: `/test` に合格した後、コミットする前。変更の目的と差分の範囲だけを渡し、自己評価は伝えない

## 全体の仕組み

### ロジックの多くはC#ではなくシーンにある

ビルド対象のシーンは、最初に開く `Assets/Scenes/Title.unity`（タイトル画面。`TitleScreen` が選択を受け取るだけ）と、本編の `Assets/Scenes/Game.unity` です。エディタで `Game.unity` を直接再生すると、タイトルを通らずプロローグから始まります。`Game.unity` の中にFungusのFlowchartが2つあり、FlowchartのブロックとC#のコンポーネントが互いに呼び合っています。

- `Flowchart`: ストーリーと会話（約100ブロック）。変数 `turn` と `player_name` は、`GameManager` と `PlayerProfile` が持つ値の写しです。
- `BattleFlowchart`: バトルの流れ。変数（`enemy`、`damage`、`is_critical`、`is_battle_ended`、`on_end_message` など）で `BattleManager` と値を受け渡します。

そのため、コード上で呼び出し元がないC#メソッドも、FlowchartやUnityEventから使われていることがあります。publicメソッド、シリアライズされたフィールド、Fungusのメッセージ、Flowchartの変数を改名・削除する前に、`Game.unity` とプレハブをその名前で検索してください。シーンは約12.5万行のYAMLなので、全体を読まずにgrepを使います。日本語は `\uXXXX` の形で保存されていることがあります。

スクリプトは `GameObject.Find("Player")` のように、オブジェクトを名前でも探しています（`"GameManager"`、`"Flowchart"`、`"BattleFlowchart"` など）。シーン上のオブジェクト名を変えると動かなくなります。

### ストーリー進行: `turn`

整数 `turn` がストーリー全体を動かします。正本は `GameManager` で、変える入口は `GameManager.ChangeTurn` だけです。Flowchartの変数 `turn` を更新し、`onTurnUpdate` を発火するところまでをまとめて行います。Flowchartからは、独自のFungusコマンド `SetTurn` がこれを呼びます。

ゲームの開始処理は `GameManager.Start` にあり、ロード後や「つづきから」を選んだときは状態を復元し、そうでなければ `GameStart` ブロックを実行します。

`onTurnUpdate` を受け取るのは次の2つです。

- `TurnDrivenObjectUpdater`: ターンで変わるキャラやエリアを、各オブジェクトの `TurnDrivenObject` が持つ一覧に揃えます。
- `MissionManager`: そのターンのミッションを表示します。定義は `Assets/Missions/MissionDictionary.asset` にあります。

`TurnDrivenObject` の一覧には、「何ターンから、どうなるか」をターンの順に書きます。要素ごとに種類を選びます。

- `State`: 表示（`active`）、位置、絵、当たり判定に入っただけで反応するか（`fireOnCollision`）
- `Message`: 話しかけたときにFlowchartへ送るメッセージ。空なら反応しない

守ること:

- 要素は、同じ種類の次の要素まで続きます。`State` と `Message` は互いに影響しません。
- 使う種類は、必ずターン1から書きます。使わない種類は、シーンに置かれたときの値がずっと使われます。
- 出来事の結果はこの一覧に書き、`SetTurn` で反映します。Flowchartが動かすのは会話中の一時的な演出だけで、終わるまでに元へ戻します。
- 暗転している間に切り替えたいときは、そこに途中のターン（森の戦闘後の10、ヌシ戦後の22など）を挟みます。

### セーブ

右上のセーブアイコンから手動で保存し、`Application.persistentDataPath` の `save.json` に書きます。ターンが変わると、その出来事が終わったときに別の `autosave.json` へオートセーブします。起動時は、タイトル画面で続きからか最初からかを選びます。保存する項目と理由は `docs/save-data.md` にあります。コードは `Assets/Scripts/Save` です。

- `GameSaveData`: 保存する値だけを持つ。項目の意味を変えたら `CurrentVersion` を上げる
- `SaveCheckpoint`: 保存の規則。イベント中（ブロックの実行、選択肢、戦闘）に保存したら、そのイベントが始まる直前の状態を使う
- `GameStateService`: 各所から状態を集め、各所へ戻す
- `OptionalEnemyRegistry`: 倒すかどうかがプレイヤー次第で、ターンから決まらない敵の登録簿
- `AutoSaveTrigger`: オートセーブの規則。ターンの変化を覚えておき、出来事が終わったら1回だけ保存する。ロードで届いた通知では保存しない
- `AutoSaveIndicator`: 「AUTO SAVING...」と「AUTO SAVE COMPLETE!」の表示
- `GameSaveService`: ファイルへの保存と、シーンを読み込み直すロード。タイトルから本編へ移る `BeginGame` も同じ仕組みを使う
- `SaveSlots`: 手動とオートの2つの保存先。起動時は、後に保存した方から始める
- `ManualSaveMenu`: メニュー。`CapturesClick` がtrueの間、会話、インタラクト、攻撃はクリックを無視する

`FungusManager` はロードでシーンを読み込み直しても残ります。画面の暗転や音量など、そこに残る状態は `GameSaveService` が戻します。

### インタラクト

`InteractionTrigger` は、プレイヤーが当たり判定の中でクリックすると `onInteract` を発火します。`fireOnCollision` が有効なら、入っただけで発火します。

`MessageTrigger` はこれを継承し、Flowchartに `message` を送ってプレイヤーの移動を止めます。実行中のブロックがなくなると、移動を再開します。`DontStopTalkOnce()` を呼ぶと、もう1回分の会話が終わるまで待ちます。NPC、アイテム、敵はすべてこの仕組みを使っています。

### バトル

1. `EnemyController` は、当たり判定に**2回目**に入ったときにバトルを始めます。敵の当たり判定は二重で、外側が発見と追跡、内側が接触用です。
2. 敵は自身の情報を `BattleFlowchart` の変数に書き込み、`MessageTrigger.InvokeBlock()` を呼びます。敵（`isEnemy`）の `message` は、常に `encounter` で上書きされます。
3. `BattleFlowchart` が `BattleManager` を使ってターンを進めます。`AttackManager` はタイミングバーを動かし、クリックされると `attacked` を送ります。`CriticalManager` は当たり判定の重なりでクリティカルを判定します。

敵ごとの名前、レベル、HP、タイミングバーの設定は `EnemySetting` にあります。戦闘中のHPと勝敗の判定は `BattleParticipantStatus` と `HitPoints` が持ちます。プレイヤーの名前、レベル、XPは `PlayerProfile` にあり、`PlayerProfileService` を通して変更します。攻撃力は `BattleManager` に直接書かれています。

### 独自のFungusコマンド

`Assets/Scripts/Fungus/Commands` にあります。名前空間は `Fungus` ですが、同梱ライブラリとは別のものです。`OnEnter()` のどの経路でも、`Continue()` をちょうど1回呼んでください（コールバックからでも構いません）。呼ばないとブロックが止まり、2回呼ぶと余分に進みます。

### アイテム

アイテムの定義（ID、名前、説明、画像）は `Assets/Items/ItemDictionary.asset` にあります。入手方法は2つです。

- マップに置く: `WorldItem` に `itemId` を設定する
- 会話で渡す: Fungusの `InvokeMethod` から `ItemCollectionService.CollectItem(id)` を呼ぶ

IDは0から連番です。取得状況は `ItemCollection` が持ち、セーブデータの一部として保存されます。最初から始めると空です。

## ブランチ運用

`develop` は使いません。`main` を定期的に更新するため、次の流れで進めます。

1. `main` から親ブランチを作る
2. 親ブランチから子ブランチを作り、作業する
3. 子ブランチから親ブランチへPRを出す
4. 最後にユーザーが確認し、親ブランチから `main` へPRを出す

`main` は `toripppppy/y-rpg-again` の `main` を指します。本家の `totosuki/y-rpg` には、PRもpushもしません。`gh` では `-R toripppppy/y-rpg-again` を指定してください。

## リポジトリの注意点

- `Assets/Fonts/` は容量が大きいためgitの管理外です。クローンしただけではフォントが揃いません。
- `UserSettings/` は `.gitignore` に入っていますが、一部のファイルは今も追跡されています。エディタを開くと、無関係な差分が出ることがあります。
- アセットは、対応する `.meta` ファイルと一緒にコミットしてください。参照には `.meta` 内のGUIDが使われます。
- ドメイン駆動設計を用いたリファクタリングを試みている最中です。改修の際にはDDDの視点を持ちこみ、ユーザーに説明してください。
