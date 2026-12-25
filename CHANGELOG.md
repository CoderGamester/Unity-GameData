# Changelog
All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](http://keepachangelog.com/en/1.0.0/)
and this project adheres to [Semantic Versioning](http://semver.org/spec/v2.0.0.html).

## [2.0.1] - 2026-12-25

**Fixed**:
- Configuration lookups reflect changes to the serialized list, including edits to an existing entry.
- The Config Browser refreshes when `ConfigsProvider` replaces entries without changing their count. It shows keyed ID `0` as a collection entry.

**Changed**:
- Each access to `ConfigsDictionary` builds a read-only snapshot. Reuse the snapshot for multiple lookups and read the property again after editing the list.

**Docs**:
- The Designer Workflow and Reactive UI Demo (uGUI) guides explain when to import TMP Essential Resources.

## [2.0.0] - 2026-12-23

**Changed**:
- **Breaking:** `GetConfig<T>()` and `TryGetConfig<T>()` look up singleton registrations. Use the ID overloads for keyed configurations, including ID `0`.
- **Breaking:** Legacy JSON containing only ID `0` for a type requires an explicit `ConfigKind`. Pass the same kind map to bulk imports of ambiguous, unregistered types. Newly written trusted payloads record each kind. See the [migration guide](https://github.com/CoderGamester/Unity-GameData/tree/2.0.0#migrate-legacy-configuration-json).

**Fixed**:
- Nested observable field batches publish the consolidated value after the outer batch ends.
- Group batches finish releasing the remaining fields when an observer throws, so those fields can deliver later updates.

**Docs**:
- Added a runnable singleton and keyed configuration example and clarified bit-exact `floatP` JSON round trips.

## [1.1.0] - 2026-11-30

**New**:
- **Deterministic `floatP` serialization**: Marked `floatP` as `[Serializable]` with serialized `_raw` bits so it persists bit-exactly in Unity `ScriptableObject` assets and `JsonUtility`.
- Added `FloatPJsonConverter` (serializing bit-exact IEEE binary32 raw `uint` values) and registered it in `ConfigsSerializer` and `ConfigTypesBinder` so `floatP` fields round-trip cleanly in `TrustedOnly` and `Secure` modes.
- Added `FloatPPropertyDrawer` (UI Toolkit with IMGUI fallback) so `floatP` fields display and edit as readable floats in the Unity Inspector.

**Changed**:
- Declared Unity 6000.0 as the package minimum and documented 6000.0.x, 6000.3.x, and 6000.5.x as compatibility reference streams.

**Fixed**:
- Fixed `ConfigsScriptableObjectInspector` row layout clipping on narrow Inspector widths by stacking the entry key header above the value foldout.

## [1.0.3] - 2026-08-04

**Changed**:
- Added the `com.unity.test-framework.performance` (3.5.0) dependency so the package's test assemblies compile when tests are enabled.
- Improved public API documentation and automated coverage across the data, observable, serialization, configuration, and math utilities.

**Removed**:
- **BREAKING** — Removed the unused public `IConfigBackendService` interface. Consumers that implemented it must remove the implementation or vendor the two-method interface locally.
- Removed the unused `com.cysharp.unitask` dependency from the runtime assembly and Migration sample.

## [1.0.2] - 2026-04-26

**New**:
- Added `CLAUDE.md` wrapper at the package root that imports `AGENTS.md` for Claude Code integration

**Changes**:
- Reorganized editor menu items under `Tools/GameLovers/Game Data/...` to align with the GameLovers Services package layout: `Tools/Game Data/Config Browser` → `Tools/GameLovers/Game Data/Config Browser`; `Tools/Game Data/Observable Debugger` → `Tools/GameLovers/Game Data/Observable Debugger`
- Moved Designer Workflow sample `[CreateAssetMenu]` paths from `GameData Samples/Designer Workflow/...` to `GameLovers GameData Samples/Designer Workflow/...` (`LootTableAsset`, `GameSettingsAsset`, `EnemyConfigsAsset`)
- Improved the  `README.md` and `AGENTS.md`documentation

**Fixes**:
- Fixed `ConfigValidationServiceTests.ValidateAll_ReportsFieldsAndConfigIds` test throwing exceptions.

---

## [1.0.1] - 2026-02-06

**New**:
- Added new unit tests for `ConfigTreeBuilder`, `ConfigValidationService`, and `ConfigsEditorUtil`

**Changes**:
- Decomposed monolithic `ConfigBrowserWindow` and `MigrationPanelElement` into MVC architecture
- Simplified `README.md` by removing the inline package structure and contents

---

## [1.0.0] - 2026-01-21

**New**:
- Merged `com.gamelovers.configsprovider` into this package
- **Security**: Added `ConfigTypesBinder` to whitelist allowed types during deserialization, preventing type injection attacks
- Added `ConfigsProvider` for type-safe config storage and versioning
- Added `ConfigsSerializer` for JSON serialization with backend sync support
- Added `ConfigsScriptableObject` for ScriptableObject-based config containers
- Added `IConfigsProvider`, `IConfigsAdder`, `IConfigsContainer` interfaces
- Added Newtonsoft.Json dependency for serialization
- Added Unity 6 UI Toolkit support for `ReadOnlyPropertyDrawer` and `EnumSelectorPropertyDrawer` with IMGUI fallback for custom inspector compatibility
- Added `Runtime/link.xml` to prevent code stripping of core serialization logic
- Added Newtonsoft JSON converters for `Color`, `Vector2`, `Vector3`, `Vector4`, and `Quaternion` to `ConfigsSerializer`
- Added `ComputedField<T>` for derived observables with automatic dependency tracking, with fluent `Select` and `CombineWith` extension methods 
- Added `ObservableHashSet<T>` collection type with observation and batch support
- Added `ObservableBatch` to scope/batch observable updates
- Added `Configs.Validation` framework with `[Required]`, `[Range]`, and `[MinLength]` attributes
- Added Editor-only config validation tooling (`EditorConfigValidator`, `ValidationResult`)
- Added `Secure` serialization mode to `ConfigsSerializer` for safe remote payloads
- Added config schema migration framework (Editor-only) and migration window (`MigrationRunner`, `IConfigMigration`, `ConfigMigrationAttribute`)
- Added unified Config Browser editor tooling (window + UI Toolkit elements)
- Added ScriptableObject inspector tooling for config containers (`ConfigsScriptableObjectInspector`)
- Added Observable Debugger editor tooling and debug registry (`ObservableDebugWindow`, `ObservableDebugRegistry`)
- Added observable resolver types (`ObservableResolverField`, `ObservableResolverList`, `ObservableResolverDictionary`)

**Changes**:
- **BREAKING**: Package renamed from `com.gamelovers.dataextensions` to `com.gamelovers.gamedata`
- Improved IL2CPP/AOT safety for `SerializableType<T>` with better type resolution
- Optimized `EnumSelector` with static dictionary caching and O(1) lookups
- `IConfigBackendService` now uses `UniTask` instead of `System.Threading.Tasks.Task` for async operations (`GetRemoteVersion`, `FetchRemoteConfiguration`)
- Added `com.cysharp.unitask` (2.5.10) as a package dependency

**Fixes**:
- Fixed `EnumSelector.SetSelection` to correctly handle enums with explicit/non-contiguous values

---

## [0.7.0] - 2025-11-03

**New**:
- Added `Rebind` functionality to all Observable classes (`ObservableField`, `ObservableList`, `ObservableDictionary`) allowing rebinding to new data sources without losing existing observers
- Added `Rebind` methods to all Observable Resolver classes (`ObservableResolverField`, `ObservableResolverList`, `ObservableResolverDictionary`) to rebind to new origin collections and resolver functions
- Added new `IObservableResolverField` interface with `Rebind` method for resolver field implementations

## [0.6.7] - 2025-04-07

**New**:
- Added the `UnityObjectExtensions` to help add extra logic to Unity's `GameObject` type objects

## [0.6.6] - 2024-11-30

**Fixes**:
- `ObservableDictionary.Remove(T)` no longer sends an update if id doesn't find the element to remove it

## [0.6.5] - 2024-11-20

**Fixes**:
- Fixed the issues of `ObservableDictionary` when subscribing/unsubscribing to actions while removing/adding elements
- Fixed the issues of `ObservableList` when subscribing/unsubscribing to actions while removing/adding elements

## [0.6.4] - 2024-11-13

**Fixes**:
- Fixed the unit tests for `ObservableDictionary` that was preventing some builds to run

## [0.6.3] - 2024-11-02

**Fixes**:
- Fixed the compilation issues of `ObservableDictionary`

## [0.6.2] - 2024-11-02

**New**:
- Added the `ObservableUpdateFlag` to help performance when updating subscribers to the `ObservableDictionary`. By default is set `ObservableUpdateFlag.KeyUpdateOnly`

**Fixes**:
- Fixed an issue that would no setup Remove update action to Subscribers when calling `Clear` on the `ObservableDictionary`

## [0.6.1] - 2024-11-01

**Fixes**:
- Fixed an issue that would crash the execution when calling `Remove()` & `RemoveOrigin` from `ObservableResolverDictionary`

## [0.6.0] - 2023-08-05

**Changes**:
- Improved the `ObservableResolverList` and `ObservableResolverDictionary` data types to properly resolve lists and dictionaries with different data types from the original collection.

## [0.5.1] - 2023-09-04

**Fixes**:
- Added StructPair data type to support both object and struct type containers, improving memory usage performance.

**Fixes**:
- Fixed the dispose extension methods for GameObject and Object, removing pragma directives and adding null reference check in GetValid method to avoid unwanted exceptions

## [0.5.0] - 2023-08-05

**Fixes**:
- Added **floatP**, a deterministic floating-point number type, enhancing precision and predictability in mathematical operations. Including arithmetic and comparison operators for floatP to support complex calculations and conversion methods between floatP and float types.

## [0.4.0] - 2023-07-30

**Fixes**:
- Added utility methods and extensions for Unity's Object and GameObject types, enhancing the codebase's functionality.
- Introduced a SerializableType struct for viewing, modifying, and saving types from the inspector, with serialization support and compatibility with filter attributes.

## [0.3.0] - 2023-07-28

**New**:
- Added support for observing field updates with previous and current values in the ObservableField class.
- Introduced a UnitySerializedDictionary class that allows serialization of dictionaries in Unity.

## [0.2.0] - 2020-09-28

**New**:
- Added new `ObservableResolverList`, `ObservableResolverDictionary` & `ObservableResolverField` to allow to create observable types without referencing the collection directly
- Added Unit tests to all data types in the project

**Changes**:
- Removed `ObservableIdList` because it's behaviour was too confusing and the same result can be obtained with `ObservableList` or `ObservableDictionary`
- Removed all Pair Data and moved them to new `Pair<Key,Value>` serialized type that can now be serializable on *Unity 2020.1*
- Moved all `Vector2`, `Vector3` & `Vector4` extensions to the `ValueData` file

## [0.1.1] - 2020-08-31

**Changes**:
- Renamed Assembly Definitions to match this package
- Removed unnecessary files

## [0.1.0] - 2020-08-31

- Initial submission for package distribution
