# DIVE RACE AudioManager 統合資料

> この資料は現在の実装に合わせた使用手順・統合手順です。音の設定は
> `AudioData`と`AudioLibrary`（ScriptableObject）で管理します。

## 1. 概要

本資料は、Repository内にあるAudioManager関連の実装を、DIVE RACE本編で使用・統合する際の参照資料です。対象は次の機能です。

- 音の設定のScriptableObject管理（`AudioData`）
- AudioIdによる音の呼び出し（`AudioManager.Instance.PlaySE(AudioId.○○)`）
- AudioIdの自動生成（`AudioLibrary`の保存時に`AudioId.cs`を更新）
- BGMのフェードアウト・フェードイン、クロスフェード
- SEの2D再生・3D再生（ループするSEを含む）
- SEのフェードイン・フェードアウト停止（クリップごとの時間設定）と、すべてのSEの一括停止
- AudioMixerによるMaster・BGM・SEの音量調整
- シーン上の3D音源の制御（遮蔽、接近速度、落下速度）

現時点で確認できる状態は次のとおりです。

| 区分 | 状態 |
|---|---|
| AudioManager（シングルトン、BGM・SE再生、Mixer音量） | 実装済み。本編にマージ済み |
| AudioData・AudioLibrary・AudioId（自動生成） | 実装済み。本編にマージ済みで、使用できている |
| SEのループ再生、フェードイン、`StopSE`、`StopAllSE` | 実装済み。`AudioManagerTester`のキー操作で確認する（10章）。本編での使用状況は未確認 |
| ManagedAudioSource・3Dコントローラー | 実装済み。検証シーンで動作確認済み |

「実装済み」はコードが存在することを示し、「本編で動作確認済み」を意味しません。

## 2. システム構成

### 2.1 役割

- **AudioManager**  
  シングルトン。BGM・SEの再生、フェード、AudioMixerの音量調整を担当します。`DontDestroyOnLoad`でシーンをまたいで常駐します。
- **AudioData**  
  音1つ分の再生設定（ScriptableObject）です。AudioClip、Channel、音量、ピッチ、ループ、3D設定、フェードアウト時間を持ちます。
- **AudioId**  
  音を識別するenumです。`AudioIdGenerator`が自動生成するため、手動で編集しません。
- **AudioEntry**  
  ID名と`AudioData`を1組にした構造体です。`AudioLibrary`のリストの1行分です。
- **AudioLibrary**  
  ID名と`AudioData`の対応表（ScriptableObject）です。ID名の自動補正と検証も行います。
- **AudioIdGenerator**  
  `AudioLibrary`のID名から`AudioId.cs`を自動生成するエディタ拡張です。`Editor`フォルダに配置します。
- **ManagedAudioSource**  
  シーン上に置くAudioSourceを`AudioData`で管理するコンポーネントです。複数のコントローラーによる音量補正を、掛け算で合成します。
- **OcclusionAudioController / RelativeAudioController / PlayerFallAudioController**  
  遮蔽、接近速度、落下速度による音量・音質の変化を担当します。いずれも`ManagedAudioSource`が必須です。
- **AudioMixer**  
  `AudioResearchMixer`。`Master`の下に`BGM`と`SE`のグループがあり、公開パラメータは`MasterVolume`、`BGMVolume`、`SEVolume`です。

### 2.2 呼び出しと更新の流れ

```mermaid
flowchart TD
    G[ゲームのスクリプト] -->|PlayBGM / PlaySE / StopSE| M[AudioManager]
    M -->|AudioIdからAudioDataを検索| L[AudioLibrary]
    L --> D[AudioData]
    M -->|設定を適用して再生| S[AudioSource（BGM 2つ・SEプール）]
    S --> X[AudioMixer（BGM / SEグループ → Master）]
    C[シーン上の音源] --> R[ManagedAudioSource]
    R -->|AudioDataを直接参照| D
    R --> X
```

新しい音を追加したときの、AudioIdの更新の流れは次のとおりです。

```mermaid
flowchart LR
    E[AudioLibraryにID名とAudioDataを登録] --> F[AudioLibraryを保存]
    F --> H[AudioIdGenerator]
    H --> I[AudioId.csを更新]
    I --> J[Unityが再コンパイル]
    J --> K[AudioId.ID名をコードで使用できる]
```

### 2.3 音量の決まり方

- **BGM**：`AudioData.Volume` × フェード係数（0～1）
- **SE（AudioManagerから再生）**：`AudioData.Volume`（再生開始のフェードイン中は0から上がり、停止時のフェード中は0へ下がる）
- **シーン上の音源**：`AudioData.Volume` × 各コントローラーの補正値（最終的な上限は1）

いずれもAudioMixerの`BGM`または`SE`グループを通るため、プレイヤーの音量設定（Mixer）が最後に掛かります。フェードは、Mixerではなく`AudioSource.volume`で行うため、音量設定とは独立しています。

### 2.4 初期化

`AudioManager`は、`Awake`で次の処理を行います。実行順序は`DefaultExecutionOrder(-100)`で、他のスクリプトより先に初期化されます。

1. シングルトンの確認（すでに別の`AudioManager`がある場合は、このGameObjectを破棄する）
2. `DontDestroyOnLoad`の設定（親がある場合はルートへ移動する）
3. AudioMixerから`BGM`・`SE`のグループを取得（Inspectorで未設定の場合）
4. BGM用のAudioSourceを2つ生成
5. SE用のAudioSourceプールを生成（初期8個）
6. `AudioLibrary`から、AudioIdとAudioDataの対応表を作成

## 3. ファイル構成と責務

### 3.1 本編統合に必要なファイル

| 相対パス | 役割 | 本編利用 | 注意事項 |
|---|---|---:|---|
| `Assets/Scripts/AudioData.cs` | 音1つ分の再生設定 | 必須 | |
| `Assets/Scripts/AudioEntry.cs` | ID名とAudioDataの1組 | 必須 | |
| `Assets/Scripts/AudioLibrary.cs` | 対応表。ID名の補正・検証 | 必須 | |
| `Assets/Scripts/AudioId.cs` | 音を識別するenum | 必須 | 自動生成。手動で編集しない |
| `Assets/Scripts/Editor/AudioIdGenerator.cs` | AudioIdの自動生成 | 必須 | `Editor`フォルダの外では動かない |
| `Assets/Scripts/AudioManager.cs` | 再生・フェード・Mixer音量 | 必須 | シーンに1つだけ配置する |
| `Assets/ScriptableObjects/AudioLibrary.asset` | 対応表の実体 | 必須 | AudioManagerの`Libraries`に登録する |
| `Assets/Audio/Mixers/AudioResearchMixer.mixer` | Master・BGM・SEの音量管理 | 必須 | 公開パラメータ名を合わせる |
| `Assets/Scripts/ManagedAudioSource.cs` | シーン上の音源の管理 | 必要な場合 | シーン上に音源を置く場合は必須 |
| `Assets/Scripts/OcclusionAudioController.cs` | 遮蔽 | 必要な場合 | `ManagedAudioSource`が必須 |
| `Assets/Scripts/RelativeAudioController.cs` | 接近速度による音量補正 | 必要な場合 | `ManagedAudioSource`が必須 |
| `Assets/Scripts/PlayerFallAudioController.cs` | 落下速度による音量・ピッチ | 必要な場合 | `ManagedAudioSource`が必須 |

### 3.2 テスト・検証用ファイル

| 相対パス | 内容 |
|---|---|
| `Assets/Scripts/AudioManagerTester.cs` | キー操作での動作確認（10章） |
| `Assets/Scripts/MovingAudioSource.cs` | 音源を直線移動させる検証用 |
| `Assets/Scenes/Scene_AudioManager.unity` | AudioManager、AudioManagerTester、電車の音（`Train_Moving`）、環境音（`Ambient_Factory`）、落下の風音（`Player`）を配置した検証シーン |
| `Assets/Scenes/Scene_Research_Audio.unity`、`Scene_Research_Audio_2.unity` | 3D音響の検証シーン |
| `Assets/Prefabs/MovingAudioEmitter.prefab` | 移動する音源の検証用 |
| `Assets/Audio/AudioClips/Test/`、`Assets/ScriptableObjects/Test/` | 検証用の音声とAudioData |

## 4. AudioData

Projectウィンドウで右クリック → Create → Audio → AudioData で作成します。1つの音につき、1つのアセットです。

| 項目 | 内容 |
|---|---|
| Clip | 再生するAudioClip |
| Channel | `BGM`または`SE`。出力先のMixerグループの種類 |
| Volume | 基準音量（0～1） |
| Pitch Range | 再生のたびに、この範囲（最小値・最大値）からランダムにピッチを選ぶ。固定する場合は同じ値にする |
| Loop | ループ再生するかどうか |
| Spatial Blend | 0 = 2D、1 = 3D。`PlaySE`は2D、`PlaySEAt`は3Dで再生するため、主にシーン上のAudioSourceに使う |
| Min Distance / Max Distance | 3Dの減衰距離 |
| Rolloff Mode | 3Dの減衰方式 |
| Doppler Level | ドップラー効果の強さ（0～5） |
| **Fade In Time** | `AudioManager`でSEを再生するときの、フェードイン時間（秒）。0の場合は、フェードインせずに、基準音量ですぐに再生する |
| **Fade Out Time** | `StopSE`で停止するときの、フェードアウト時間（秒）。0の場合は、フェードアウトせずに即座に停止する |

`ApplyTo(AudioSource)`で、AudioSourceに上記の設定を適用できます（再生は行いません）。出力先のMixerグループは、`AudioManager.Instance.GetMixerGroup(Channel)`で取得します。

`Fade In Time`と`Fade Out Time`は、`AudioManager`から再生・停止するSEにだけ使用します。BGMのフェード時間は、`PlayBGM`・`StopBGM`の引数で指定します。シーン上の音源（`ManagedAudioSource`）には使用しません。既存のAudioDataは0のままなので、動作は変わりません。

## 5. AudioIdとAudioLibrary

### 5.1 仕組み

- `AudioLibrary`は、「ID名 → AudioData」の対応表です。Create → Audio → AudioLibrary で作成し、`AudioManager`の`Libraries`に登録します。通常は1つです。
- `AudioLibrary`には、ID名（文字列）が保存されます。
- `AudioId`は、`AudioLibrary`に入力したID名から、`AudioIdGenerator`が自動生成するenumです。
- enumの番号は、名前から自動で決まります。他のIDを追加・削除しても、既存の番号は変わりません。
- `AudioManager`は、起動時に、ID名から`AudioId`を取得して対応表を作ります。
- シーン上に置く音（`ManagedAudioSource`）は、`AudioId`ではなく`AudioData`を直接割り当てます。

### 5.2 新しい音の追加手順

1. `AudioData`を作成し、Clipなどを設定する（4章）。
2. `AudioLibrary`のInspectorで行を追加し、`Name`にID名を入力して、`AudioData`を割り当てる（例：`PlayerJump`）。
3. `AudioLibrary`を保存する（Ctrl+S、またはFile → Save Project）。`AudioId.cs`が自動で更新され、Unityが再コンパイルする。
4. 再コンパイルが完了したら、コードから`AudioId.PlayerJump`のように指定して再生する。

手動で更新する場合は、メニューの Tools → Audio → AudioIdを更新 を実行します。`AudioLibrary`のInspector右上の「︙」メニューからも実行できます。

### 5.3 ID名のルール

入力した名前は、自動で補正されます（例：`seWind` → `SeWind`、`Se Attack` → `Se_Attack`）。

- 先頭の英字を大文字にする
- 空白とアンダースコアを、1つのアンダースコアに統一する
- 先頭と末尾のアンダースコアを削除する

使用できるのは、英数字とアンダースコアのみです（アンダースコアは名前の途中のみ）。先頭は英字にします。`None`は未設定を表すため、使用できません。

使用できない名前や重複は、Inspectorに警告が表示されます。使用できない名前が残っていると、`AudioId`は更新されず、エラーが表示されます。

### 5.4 注意点

- `AudioId.cs`は自動生成のファイルです。手動で編集すると、次の更新で上書きされます。
- 使用中のIDの行を削除したり、名前を変更したりすると、そのIDを使っているコードでコンパイルエラーになります。コンパイルエラーの間は`AudioId`を更新できないため、行を元に戻すか、コードを直してから保存します。
- ゲーム実行中は`AudioId`を更新できません。実行中に保存した場合は、停止後にメニューから更新します。
- 行を削除したあとは、`AudioLibrary`を保存すると`AudioId`から削除されます。
- `AudioIdGenerator`は、プロジェクト内のすべての`AudioLibrary`を対象にします。登録のないIDは、更新時に`AudioId.cs`から削除されます。
- 同じID名を複数の`AudioLibrary`に登録した場合は、先に登録されたものを使用します（警告が表示されます）。

## 6. AudioManager

### 6.1 配置ルール

- シーンに**1つだけ**配置します。重複した場合は、後から生成されたものが破棄されます。
- 起動時にルートへ移動し、`DontDestroyOnLoad`でシーンをまたいで常駐します。
- 層シーンをAdditiveでロード・アンロードする構成では、常駐側のシーンに配置し、Additive側のシーンには配置しないでください（アンロード時に消えるため）。

Inspectorの設定項目は次のとおりです。

| 項目 | 内容 |
|---|---|
| Audio Mixer | 音量管理に使用するAudioMixer |
| 公開パラメータ名 | `MasterVolume`、`BGMVolume`、`SEVolume`（Mixerに合わせる） |
| 出力先Mixerグループ | 未設定の場合は、Mixerの`Master/BGM`、`Master/SE`を自動で探す |
| SEプール | 初期8個、上限24個 |
| Libraries | `AudioLibrary`を登録する。通常は1つ |

### 6.2 API

| メソッド | 内容 |
|---|---|
| `PlayBGM(data, fadeOutTime = 1f, fadeInTime = 1f, waitFadeOut = false)` | BGMを再生する。再生中のBGMはフェードアウトさせて切り替える |
| `PlayBGM(id, ...)` | AudioIdで指定してBGMを再生する（引数は`data`版と同じ） |
| `StopBGM(fadeOutTime = 1f)` | BGMをフェードアウトして停止する |
| `PlaySE(data)` | SEを2Dで再生する |
| `PlaySE(id)` | AudioIdで指定してSEを2Dで再生する |
| `PlaySEAt(data, position)` | SEを指定位置から3Dで再生する |
| `PlaySEAt(id, position)` | AudioIdで指定してSEを指定位置から3Dで再生する |
| `StopSE(data, fadeOutTime = null)` | 再生中のSEを停止する。同じSEが複数再生中の場合は、すべて停止する |
| `StopSE(id, fadeOutTime = null)` | AudioIdで指定してSEを停止する |
| `StopAllSE(fadeOutTime = null)` | 再生中のすべてのSEを停止する |
| `GetMixerGroup(channel)` | 指定したChannelのMixerグループを取得する |
| `SetMasterVolume(v)` / `SetBGMVolume(v)` / `SetSEVolume(v)` | Mixerの音量を0～1で設定する |
| `CurrentBGM`（プロパティ） | 再生中（フェードイン中を含む）のBGMのAudioData。なければnull |

`data`を受け取るものはAudioDataを直接渡す版、`id`を受け取るものはAudioIdで指定する版です。呼び出す側（PlayerやEnemyなど）は、AudioId版を使います。AudioData版は、`AudioLibrary`に登録しない特別な音に使えます。

### 6.3 BGMの挙動

- AudioSourceを2つ使い、新しいBGMを空いている方で再生します。BGMは常に2Dです。
- 既定はクロスフェード（フェードアウトとフェードインを同時に実行）です。`waitFadeOut: true`にすると、フェードアウトが終わってからフェードインします。
- 同じBGMが再生中（フェードイン中を含む）なら、何もしません。
- フェード中に別のBGMへ切り替えた場合、フェードアウト途中だった音は、その場で止まります。
- フェードは`Time.unscaledDeltaTime`で進むため、ポーズ中（`timeScale = 0`）も止まりません。フェードの補間は線形です。

### 6.4 SEの挙動

**再生**

- AudioSourceのプール（初期8個、上限24個）から再生します。空きがなければ増やし、上限に達したら古いものから上書きします。
- 上書きのとき、ループ中の音は、ほかに上書きできる音がある限り上書きしません。フェードアウト中の音は、上書きの対象です。
- `PlaySE`は、AudioDataのSpatial Blendにかかわらず2D、`PlaySEAt`は3Dで再生します。
- `Loop`がオンのAudioDataは、ループ再生されます。停止するまで鳴り続けます。
- AudioDataの`Fade In Time`が0より大きい場合は、音量0から基準音量まで、その時間でフェードインして再生します。ループするSEと、1回だけ鳴るSEのどちらも対象です。
- 2Dのループ音（`PlaySE`）は、同じ音がすでに再生中なら、重ねずに何もしません。
- 3Dのループ音（`PlaySEAt`）は、呼び出すたびに別の音として再生します。
- AudioDataのChannelが`SE`でない場合は、警告が出ますが、SEグループで再生されます。

**停止**

- `StopSE`は、指定したAudioDataを再生中のSEを、すべて止めます。
- フェードアウト時間を省略した場合は、AudioDataの`Fade Out Time`を使います。引数で指定した場合は、その時間を使います。0以下の場合は、フェードアウトせずに即座に止めます。
- すでにフェードアウト中の音は、そのまま続きます（0以下を指定すると、その場で止まります）。
- フェードイン中に停止した場合は、フェードインを中断し、その時点の音量からフェードアウトします。
- `StopAllSE`は、再生中のすべてのSEを止めます。時間を省略した場合は、音ごとに、そのAudioDataの`Fade Out Time`を使います。
- BGMと、シーン上の音源（`ManagedAudioSource`）は、`StopSE`・`StopAllSE`の対象外です。
- フェードイン・フェードアウトは、`AudioSource.volume`で行い、`Time.unscaledDeltaTime`で進みます。

### 6.5 Mixer音量

0～1の値をデシベルに変換して、Mixerに渡します（0.0001以下は-80dB）。パラメータ名はInspectorで変更できます。

## 7. シーン上の音源（ManagedAudioSourceと3Dコントローラー）

### 7.1 ManagedAudioSource

シーン上に置くAudioSource（電車、風、環境音など）に付けます。

- 起動時に、`AudioData`の設定をAudioSourceに適用し、Channelに合ったMixerグループへ出力します。
- `Play On Start`（既定でオン）で、Start時に再生します。
- 音量は、「`AudioData.Volume` × すべての補正値」で決まります。補正値は`SetVolumeMultiplier(owner, 値)`で登録し、`RemoveVolumeMultiplier(owner)`で取り消します。
- 各コントローラーは、`AudioSource.volume`を直接書き換えません。複数のコントローラーを同じ音源に付けても、補正値が掛け算で合成されます。
- 最終的な`AudioSource.volume`は、1が上限です。接近ブーストなどで音量を上げたい音は、`AudioData`のVolumeを1より小さく（0.6程度）しておきます。
- コンポーネントを追加した時点で、AudioSourceの`Play On Awake`が自動でオフになります。

### 7.2 コントローラー

| スクリプト | 動作 | 主な設定（既定値） |
|---|---|---|
| `OcclusionAudioController` | ListenerからRaycastし、遮蔽されていると音量を下げ、ローパスをかける | listener、occlusionLayer、遮蔽時の音量倍率0.35、カットオフ22000Hz→1200Hz、smoothSpeed 5 |
| `RelativeAudioController` | 音源とListenerが近づく速度に応じて、音量を最大+50%まで上げる | listener、maxRelativeSpeed 40、approachBoost 0.5、volumeSmoothSpeed 5 |
| `PlayerFallAudioController` | Rigidbodyの落下速度に応じて、音量（倍率）とピッチを変える | 落下速度2～40m/s、音量倍率0～1、ピッチ0.8～1.3、smoothSpeed 3 |

- いずれも`ManagedAudioSource`が必須です（コントローラーを先に追加すると、必要なコンポーネントが自動で付きます）。
- `OcclusionAudioController`と`RelativeAudioController`には、`listener`（通常はメインカメラのTransform）の指定が必要です。
- `OcclusionAudioController`の`occlusionLayer`には、遮蔽物のレイヤーを指定します（検証シーンでは`Occlusion`レイヤー）。
- `PlayerFallAudioController`は、ピッチだけを自分で書き換えます。ループと再生開始は`ManagedAudioSource`に任せるため、使う`AudioData`は**Loopをオン**にします。

## 8. 使い方

BGM：

```csharp
AudioManager.Instance.PlayBGM(AudioId.BGM_LevelScene, fadeOutTime: 1f, fadeInTime: 1f);
AudioManager.Instance.StopBGM(fadeOutTime: 1f);
```

SE：

```csharp
AudioManager.Instance.PlaySE(AudioId.SE_ButtonPress);                 // 2D（UIなど）
AudioManager.Instance.PlaySEAt(AudioId.SE_ObstacleCollision, position); // 3D（位置指定）
```

ループするSEの開始と停止：

```csharp
AudioManager.Instance.PlaySE(AudioId.SE_FallingWind);                    // ループ再生（同じ音が再生中なら何もしない）
AudioManager.Instance.StopSE(AudioId.SE_FallingWind);                    // AudioDataに設定した時間でフェードアウト
AudioManager.Instance.StopSE(AudioId.SE_FallingWind, fadeOutTime: 0.5f); // 時間を指定
AudioManager.Instance.StopAllSE();                                       // 再生中のすべてのSEを停止
```

フェードインは、AudioDataの`Fade In Time`を設定するだけで、`PlaySE`・`PlaySEAt`の呼び出しは変わりません。

AudioDataを直接渡す場合（`AudioLibrary`に登録しない音）：

```csharp
AudioManager.Instance.PlaySE(seData);
AudioManager.Instance.StopSE(seData);
```

音量設定（設定画面のスライダーなど）：

```csharp
AudioManager.Instance.SetBGMVolume(0.5f);
```

シーン上の継続音（3Dの環境音など）：

1. GameObjectに`ManagedAudioSource`を追加する（AudioSourceも自動で付く）。
2. `AudioData`を割り当てる（Channelは`SE`、Spatial Blendは1、Loopをオン）。
3. 遮蔽などが必要なら、コントローラーを追加して`listener`などを設定する。

## 9. 本編への統合手順

1. `AudioData.cs`、`AudioEntry.cs`、`AudioLibrary.cs`、`AudioId.cs`、`AudioManager.cs`、`ManagedAudioSource.cs`と、使うコントローラーを、本編のプロジェクトに配置する。
2. `AudioIdGenerator.cs`を、`Editor`フォルダ（例：`Assets/Scripts/Editor`）に配置する。
3. Mixerを用意する。`Master`の下に`BGM`と`SE`のグループを作り、`MasterVolume`、`BGMVolume`、`SEVolume`を公開パラメータにする（名前が違う場合は、AudioManagerのInspectorで合わせる）。
4. 常駐するシーンに、空のGameObjectを作って`AudioManager`を付け、Mixerを割り当てる。
5. `AudioLibrary`を作成し（Create → Audio → AudioLibrary）、AudioManagerの`Libraries`に登録する。
6. 音ごとに`AudioData`を作り、`AudioLibrary`にID名とAudioDataを登録して保存する（5.2）。
7. 既存の再生処理を、`AudioManager`のAPI（`PlayBGM` / `PlaySE`）に置き換える。音はAudioIdで指定する。
8. シーン上に置いてあるAudioSourceは、`ManagedAudioSource`に置き換える。
9. 遮蔽を使う場合は、`Occlusion`レイヤーを追加し、遮蔽物のレイヤーに設定する。
10. AudioListenerがシーンに1つだけであることを確認する。

## 10. テスト計画と完了条件

`Scene_AudioManager`の`AudioManagerTester`で、次のキー操作で確認できます。テスト用のAudioDataは、Inspectorで割り当てます。

| キー | 動作 |
|---|---|
| 1 | BGM Aをクロスフェードで再生 |
| 2 | BGM Bをクロスフェードで再生 |
| 3 | BGM Bをフェードアウト完了後にフェードインで再生 |
| 4 | BGMをフェードアウトして停止 |
| 5 | SEを2Dで再生 |
| 6 | SEをこのオブジェクトの位置から3Dで再生 |
| 7 | `Time.timeScale`を0 / 1で切り替え（ポーズ中もフェードが進むか確認する） |
| 8・9・0 | AudioIdで指定したBGM・SE（2D・3D）を再生 |
| Q | SEを、AudioDataに設定したフェードアウト時間で停止 |
| W | SEを、「SE停止のフェード時間」で指定した時間のフェードアウトで停止 |
| E | 再生中のすべてのSEを、それぞれのAudioDataに設定した時間で停止 |
| R | 再生中のすべてのSEを、「SE停止のフェード時間」で指定した時間で停止 |

8・9・0キーは、現在の`AudioManagerTester`ではAudioIdに関する記述がコメントアウトされているため、動作しません。使う場合は、コメントを外し、`AudioLibrary`に登録済みのAudioIdを指定してください。

## 11. 関連ファイル

- `Assets/Scripts/AudioData.cs`
- `Assets/Scripts/AudioEntry.cs`
- `Assets/Scripts/AudioLibrary.cs`
- `Assets/Scripts/AudioId.cs`
- `Assets/Scripts/Editor/AudioIdGenerator.cs`
- `Assets/Scripts/AudioManager.cs`
- `Assets/Scripts/ManagedAudioSource.cs`
- `Assets/Scripts/OcclusionAudioController.cs`
- `Assets/Scripts/RelativeAudioController.cs`
- `Assets/Scripts/PlayerFallAudioController.cs`
- `Assets/Scripts/MovingAudioSource.cs`
- `Assets/Scripts/AudioManagerTester.cs`
- `Assets/ScriptableObjects/AudioLibrary.asset`
- `Assets/Audio/Mixers/AudioResearchMixer.mixer`
- `Assets/Scenes/Scene_AudioManager.unity`
