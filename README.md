# Travel Quick (TravelQuick) 1.0.0

Speeds up your own hunter's motions in the hub departure, fast travel, the wingdrake landing and the walk after arriving (10x by default, adjustable from 1x to 10x), and shortens waits such as the fade to black. No keys are needed.

## What it does

- Shortens your own hunter's travel scenes. The first motion of a departure (hub quest departure and field fast travel), the drop from the wingdrake and the motion after landing, and the walk after arriving play faster (10x by default, `1` to `10`). Other hunters, your Palico, the wingdrake and monsters are not sped up.
- Waits in departures and fast travel, such as the fade to black, are made shorter than the game's own values.
- The lift-off, the flight and the wait while hanging from the wingdrake stay at normal speed. Loading, waiting for the network, the fade that the quest start adds after a hub departure, and the wait for the wingdrake before a landing are not shortened either.

## Requirements

- Monster Hunter: World: Iceborne (PC / Steam), game version 15.23 (build 421810).
- SharpPluginLoader 2.0.0 (https://github.com/Fexty12573/SharpPluginLoader) and the .NET 8 runtime. With another version of SharpPluginLoader some features may switch themselves off.

## Installation

1. Install SharpPluginLoader 2.0.0 first.
2. Extract the zip into the game folder (the folder that contains `MonsterHunterWorld.exe`), so that `nativePC\plugins\CSharp\TravelQuick\TravelQuick.dll` exists.
3. The config file `nativePC\plugins\CSharp\TravelQuick\TravelQuick.json` is created on the first start. Edit it while the game is closed.

## Usage

Install it and it works. There are no keys.

## Settings

Timer values are in seconds. A value below `0.02` is used as `0.02`, and a value at or above the game's own value leaves that wait as it is.

| Setting | Default | Description |
|---|---|---|
| `Name` | `"TravelQuick"` | Config name used by SharpPluginLoader. Do not change. |
| `Version` | `"2"` | Config-format number, not the mod version. Leave it as it is. |
| `Enabled` | `true` | `false` changes neither the motions nor the waits. |
| `DepartSpeed` | `10` | Speed of the first departure motion (hub quest departure, field fast travel). `1` = normal speed, `1` to `10`. |
| `LandSpeed` | `10` | Speed of the drop from the wingdrake and the motion after landing. `1` to `10`. |
| `WalkSpeed` | `10` | Speed of the walk after arriving. `1` to `10`. |
| `DepartCameraGuard` | `true` | Normal speed just around the lift-off camera switch. `false` makes the departure a little shorter, but the camera switch may be skipped. |
| `MaxSeconds` | `3` | Safety limit: at most this many seconds of raised speed per travel action. `0.5` to `20`. |
| `ShortTimers` | `true` | Shortens the seven waits below. `false` keeps the game's values; only the faster motions remain. |
| `GoDelay` | `0.05` | Wait after the first departure motion, before the fade-out. |
| `GoFadeOut` | `0.15` | Fade-out of field fast-travel departures and of the Farcaster. Not used by the hub quest departure. |
| `LandBlackHold` | `0.05` | Black screen before a fast-travel landing (also used by NPC landings). |
| `FadeIn` | `0.3` | Fade-in of a fast-travel landing (and of the walk after arriving on some arrivals). Not used by the quest-start landing. |
| `FarGoFadeOut` | `0.15` | Fade-out of the far variant of the departure. |
| `FarGoHold` | `0.05` | Black screen of the far variant of the departure. |
| `FarGoFadeIn` | `0.3` | Fade-in of the far variant of the departure. |
| `WriteLog` | `false` | `true` writes a log of every travel action to `nativePC\plugins\CSharp\TravelQuick\logs\` (a new file at each game start). |

## Multiplayer

- Works in multiplayer. Only your own hunter is sped up, and it gives no combat advantage. The shorter waits apply to everyone on your PC, so other hunters' departures and landings, NPC landings and the Farcaster fade-out also look shorter on your screen. Other players' screens are not changed.
- When you depart from the hub, the move to the quest happens earlier than without the mod, and the game's own departure messages to the other players are sent that much earlier too.

## Known issues

- At 10x, the walk after arriving can stop up to about 1.3 m short of the usual spot.
- The wingdrake is not sped up, so at lift-off the hunter starts moving before the wingdrake has come close. The fade to black follows right away and hides most of it.

## Works well with

- QuestEndAuto (goes through the reward screens after a quest for you): on top of the shorter departure and travel waits, the screens after a quest go by faster too.

## Uninstallation

Close the game and delete the folder `nativePC\plugins\CSharp\TravelQuick`.

## Disclaimer

- This is an unofficial mod. It is not affiliated with Capcom or Nexus Mods. Monster Hunter is a trademark of Capcom Co., Ltd.
- The mod reads and writes values in the game's memory while the game runs. Back up your save data and use it at your own risk.
- The software is provided "as is", without warranty of any kind (see `LICENSE`). The author is not responsible for any damage resulting from its use.

## Credits

- SharpPluginLoader by Fexty (MIT License): https://github.com/Fexty12573/SharpPluginLoader

## Building from source

1. Install the .NET 8 SDK.
2. Copy `SharpPluginLoader.Core.dll` from `<game>\nativePC\plugins\CSharp\Loader\` into a folder named `ref` next to `TravelQuick.csproj` (or pass the folder with `-p:SplRefDir=<folder>/`).
3. Run `dotnet build -c Release`. The plugin is written to `bin\Release\net8.0\TravelQuick.dll`.

## License

MIT License, Copyright (c) 2026 LoneWolfYamamoto. See `LICENSE` (`LICENSE.txt` in the zip).

Source: https://github.com/LoneWolfYamamoto/TravelQuick

## 日本語

**移動シーン短縮**

拠点からの出発、ファストトラベル、翼竜からの着地、到着後の歩きで、自分のハンターのモーションを速くし（初期値 10 倍、1〜10 倍で変更可）、暗転などの待ち時間を短くします。キー操作は不要です。

### 概要

- 自分のハンターの移動シーンを短くします。出発の最初のモーション、翼竜からの降下と着地後のモーション、到着後の歩きを速く再生します（初期値 10 倍、1〜10 倍で変更可）。ほかのハンター、オトモ、翼竜、モンスターは速くしません。
- 出発やファストトラベルの暗転などの待ち時間を、ゲームの元の値より短くします。
- 飛び立ち、飛行、翼竜につかまって待つ間のモーションは通常速度のままです。ロード、通信待ち、拠点から出発したあとにクエストの開始で入る暗転、着地前に翼竜を待つ時間も短くなりません。

### 使い方

導入するだけで動きます。キー操作はありません。

### 主な設定

- `Enabled`（初期値 `true`）：`false` にすると、モーションも待ち時間も変えません。
- `DepartSpeed`、`LandSpeed`、`WalkSpeed`（初期値 `10`）：出発、着地、到着後の歩きのモーションの速さです。`1` で通常速度、最大は `10` です。
- `ShortTimers`（初期値 `true`）：`false` にすると、待ち時間はゲームの元の値のままで、モーションの高速化だけが働きます。
- `GoDelay`、`GoFadeOut` など待ち時間の 7 項目（初期値 `0.05`〜`0.3`）：出発の待ち、暗転、黒画面、画面が明るくなるまでの長さを秒で決めます。ゲームの元の値以上にした項目はゲームの値のまま変わらず、0.02 未満は 0.02 として扱います。
- `DepartCameraGuard`（初期値 `true`）：飛び立つときのカメラ切り替えの前後だけ通常速度にします。`false` にすると出発が少し短くなりますが、カメラの切り替えが飛ばされるおそれがあります。

全設定は上の英語の Settings の表にあります。

### マルチプレイ

- マルチプレイでも使えます。速くなるのは自分のハンターだけで、戦闘で有利になることはありません。待ち時間の短縮は自分の PC 上の全員に効くため、ほかのハンターの出発と着地、NPC の着地、モドリ玉の暗転も自分の画面では短く見えます。ほかの人の画面は変わりません。
- 拠点から出発するとき、クエストへ移るのが MOD なしより早くなり、ゲームがほかのプレイヤーへ送る出発の通知も、そのぶん早く送られます。

### 注意点

- 10 倍では、到着後の歩きがいつもの位置より最大約 1.3 m 手前で止まることがあります。
- 翼竜は速くしないため、飛び立つときに翼竜が近づく前にハンターが動き始めます。すぐに暗転するので、ほとんど隠れます。

### おすすめの組み合わせ

- QuestEndAuto（クエスト後の報酬画面を自動で進める MOD）：出発と移動の待ち時間に加えて、クエスト後の画面送りも短くなります。

### クレジット

- SharpPluginLoader（Fexty、MIT License）：https://github.com/Fexty12573/SharpPluginLoader

### 必要なもの

- Monster Hunter: World: Iceborne（PC / Steam）ver. 15.23（build 421810）
- SharpPluginLoader 2.0.0（https://github.com/Fexty12573/SharpPluginLoader）と .NET 8 ランタイム。ほかの版では一部の機能が止まることがあります。

### 導入

- SharpPluginLoader 2.0.0 を先に導入します。
- zip をゲームフォルダ（`MonsterHunterWorld.exe` のある場所）に展開し、`nativePC\plugins\CSharp\TravelQuick\TravelQuick.dll` の位置に置かれるようにします。
- 設定ファイル `nativePC\plugins\CSharp\TravelQuick\TravelQuick.json` は初回起動時に作られます。編集はゲームを閉じてから行ってください。

### 削除

- ゲームを閉じて `nativePC\plugins\CSharp\TravelQuick` フォルダを削除します。

### 注意

- 非公式の MOD です。Capcom および Nexus Mods とは関係ありません。Monster Hunter は株式会社カプコンの商標です。
- ゲームの実行中にメモリ上の値を読み書きします。セーブデータのバックアップを取り、自己責任でお使いください。
- 無保証です。使用によって生じた損害について、作者は責任を負いません。

### ライセンス

- MIT License（Copyright (c) 2026 LoneWolfYamamoto）。ソース：https://github.com/LoneWolfYamamoto/TravelQuick
