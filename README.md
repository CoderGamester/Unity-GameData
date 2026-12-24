# GameLovers GameData

Typed game configuration, observable state, controlled JSON serialization, deterministic `floatP` math, and Editor data tools for Unity 6.

[![Unity](https://img.shields.io/badge/Unity-6000.0%20%7C%206000.3%20%7C%206000.7-blue.svg)](https://unity.com/download)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE.md)
[![Version](https://img.shields.io/github/v/tag/CoderGamester/Unity-GameData?label=version)](CHANGELOG.md)

## When to use it

Use GameData when game data needs typed lookup, Inspector authoring, change notifications, migration, or controlled JSON serialization. It is pipeline-neutral. It does not provide network synchronization, persistence transport, retries, or a backend API.

## Unity compatibility

| Item | Current policy |
| --- | --- |
| Minimum Unity version | `6000.0` |
| Reference streams | `6000.0.x`, `6000.3.x`, `6000.7.x` |
| Reference editors | `6000.0.87f1`, `6000.3.31f1`, `6000.7.1f1` |
| Render pipeline | Pipeline-neutral |
| Validation status | Compatibility target; see the repository validation runner before treating a stream as validated. |

## Install

Add this released package to `Packages/manifest.json`:

```json
{
  "dependencies": {
    "com.gamelovers.gamedata": "https://github.com/CoderGamester/Unity-GameData.git#master"
  }
}
```

This example follows the release branch. To pin an exact version, replace `master` with a tag from [GitHub Releases](https://github.com/CoderGamester/Unity-GameData/releases).

Unity resolves the package's registry dependencies (`Newtonsoft.Json`, TextMeshPro, and the performance test framework) from its manifest. The latter two are currently included in the resolved graph; do not describe the install as dependency-free.

## First success

Save this example as `GameDataExample.cs` and attach it to an active GameObject. Enter Play Mode to see
`Potion (max players: 4)` in the Console.

```csharp
using System;
using GameLovers.GameData;
using UnityEngine;

public sealed class GameDataExample : MonoBehaviour
{
    [Serializable]
    private struct ItemConfig
    {
        public int Id;
        public string Name;
    }

    [Serializable]
    private struct GameRules
    {
        public int MaxPlayers;
    }

    private void Start()
    {
        var provider = new ConfigsProvider();
        provider.AddConfigs(item => item.Id, new[] { new ItemConfig { Id = 1, Name = "Potion" } });
        provider.AddSingletonConfig(new GameRules { MaxPlayers = 4 });

        ItemConfig potion = provider.GetConfig<ItemConfig>(1);
        GameRules rules = provider.GetConfig<GameRules>();
        Debug.Log($"{potion.Name} (max players: {rules.MaxPlayers})");
    }
}
```

Choose either a keyed collection or a singleton configuration for a type. Duplicate registrations are errors; validate the authored data before shipping.

## Main concepts

| Area | Use |
| --- | --- |
| `ConfigsProvider` / config containers | Typed keyed and singleton configuration lookup |
| `ObservableField`, `ObservableList`, `ObservableDictionary` | Notify consumers when state changes; dispose subscriptions you own |
| `ComputedField` | Derived observable values from other observables |
| `ConfigsSerializer` / `ConfigTypesBinder` | Controlled JSON payload serialization and deserialization |
| `floatP` / `MathfloatP` | Deterministic floating-point math with an IEEE 754 binary32 representation |
| `ConfigsScriptableObject`, `UnitySerializedDictionary`, `EnumSelector` | Inspector-authored configuration and editor support |

`EnumSelector` stores enum names, so numeric reordering survives; renaming or deleting a member does not. Check `HasValidSelection` before relying on the selected value.

### Serialization security

Register allowed types before deserializing a trusted payload with `TrustedOnly`. `Secure` avoids type metadata and is serialize-only; it is not a transport or authentication layer.

The `floatP` converter writes raw binary32 bits in both modes. Use `TrustedOnly` with pre-registered config types to deserialize a typed provider and preserve those bits on the round trip.

```csharp
var serializer = new ConfigsSerializer();
serializer.RegisterAllowedTypes(new[] { typeof(ItemConfig) });
```

### Migrate legacy configuration JSON

A legacy record with only ID `0` can represent a singleton or a collection with one item. The reader
requires an explicit kind for each ambiguous type. Use the application's original registration to
choose the kind. Use `[Serializable]` for configuration types you plan to write back, as in the first
example. Keep the original payload until you have validated the migrated copy.

```csharp
using System;
using System.Collections.Generic;
using GameLovers.GameData;

var serializer = new ConfigsSerializer();
serializer.RegisterAllowedTypes(new[] { typeof(GameRules), typeof(ItemConfig) });

var kinds = new Dictionary<Type, ConfigKind>
{
    [typeof(GameRules)] = ConfigKind.Singleton,
    [typeof(ItemConfig)] = ConfigKind.Collection
};

var provider = serializer.Deserialize<ConfigsProvider>(legacyJson, kinds);
var migratedJson = serializer.Serialize(provider, provider.Version.ToString());
```

In this example, `GameRules` was registered as a singleton and `ItemConfig` was keyed. Verify
`GetConfig<GameRules>()` and `GetConfig<ItemConfig>(0)` against the original data. Newly written
trusted payloads record kinds and can be reopened without a legacy map. Use the ID overloads of
`GetConfig<T>` and `TryGetConfig<T>` for keyed collections, including ID `0`.

Pass the same map to `AddAllConfigs(configs, kinds)` or `UpdateTo(version, configs, kinds)` when a bulk
import introduces a type containing only ID `0`. Existing registrations supply the kind for bulk
imports when omitted. If a custom `IConfigsProvider` or `IConfigsAdder` handles a type containing only
ID `0`, use a `ConfigsProvider` or subclass for its JSON round trip so the serializer can retain its kind.

## Editor tools and samples

Tools live under `Tools/GameLovers/Game Data/`, including Config Browser and Observable Debugger.

| Sample | What it demonstrates |
| --- | --- |
| Reactive UI Demo (uGUI) | Observable values and collections bound to uGUI |
| Reactive UI Demo (UI Toolkit) | Observable values and collections bound to UI Toolkit |
| Designer Workflow | ScriptableObject configuration, dictionaries, and enum selection |
| Migration | Previewing and applying schema migrations |

Import a sample from Package Manager and read its local README before assuming a migration or UI update happens in one callback; collection changes can produce distinct final callbacks.

If the project has no TextMeshPro resources yet, choose **Window > TextMeshPro > Import TMP Essential Resources** before entering Play Mode in Designer Workflow or Reactive UI Demo (uGUI).

## Help and changes

Read [CHANGELOG.md](CHANGELOG.md), open an [issue](https://github.com/CoderGamester/Unity-GameData/issues), and contribute through the repository. The package is MIT licensed; see [LICENSE.md](LICENSE.md).
