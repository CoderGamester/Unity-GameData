using System.Collections.Generic;
using System.Linq;
using GameLovers.GameData;
using GameLovers.GameData.Editor;
using NUnit.Framework;

namespace GameLovers.GameData.Tests
{
	/// <summary>
	/// Unit tests for <see cref="ConfigValidationService"/>, verifying that validation attributes
	/// on config fields are correctly evaluated for both full-provider and single-entry scopes.
	/// </summary>
	[TestFixture]
	public class ConfigValidationServiceTests
	{
		[Test]
		// ADMIT: ConfigValidationService reports a NULL ConfigId for singleton entries (id 0) and the real id for
		// keyed ones, so the Config Browser can label them differently.
		// RCR: ConfigValidationService.cs AddValidationErrors — drop the `configId == SingleConfigId ? null :`
		// ternary → RED (no error carries a null ConfigId). 2026-08-02
		public void ValidateAll_ReportsFieldsAndConfigIds()
		{
			// ConfigsProvider keys storage by Type, so a singleton and a keyed collection must
			// live under different types. MockValidatableConfigAlt covers the singleton role
			// (ConfigId reported as null) and MockValidatableConfig covers the keyed role
			// (ConfigId reported as the resolver-provided id).
			var provider = new ConfigsProvider();
			var invalidSingleton = new MockValidatableConfigAlt
			{
				Name = "",
				Health = 150,
				Tag = "A"
			};
			provider.AddSingletonConfig(invalidSingleton);

			var invalidList = new List<MockValidatableConfig>
			{
				new MockValidatableConfigBuilder().Invalid().Build(),
				new MockValidatableConfigBuilder().Invalid().Build()
			};

			var id = 5;
			provider.AddConfigs(_ => id++, invalidList);

			var errors = ConfigValidationService.ValidateAll(provider);

			Assert.IsTrue(errors.Any(e => e.ConfigId == null));
			Assert.IsTrue(errors.Any(e => e.ConfigId == 5));
			Assert.IsTrue(errors.Any(e => e.ConfigId == 6));

			Assert.IsTrue(errors.Any(e => e.FieldName == "Name"));
			Assert.IsTrue(errors.Any(e => e.FieldName == "Health"));
			Assert.IsTrue(errors.Any(e => e.FieldName == "Tag"));
		}

		[Test]
		// ADMIT: ConfigValidationService must report the actual ID of a keyed config, including ID 0.
		// RCR: ConfigValidationService.cs ValidateAll — restore treating ID 0 as singleton regardless of kind
		// → RED (the three errors failed the all-zero ID assertion). 2026-12-25
		public void ValidateAll_KeyedCollectionWithIdZero_ReportsZeroAsConfigId()
		{
			var provider = new ConfigsProvider();
			var invalid = new MockValidatableConfigBuilder().Invalid().Build();
			provider.AddConfigs(_ => 0, new List<MockValidatableConfig> { invalid });

			var errors = ConfigValidationService.ValidateAll(provider);

			Assert.AreEqual(3, errors.Count);
			Assert.IsTrue(errors.All(error => error.ConfigId == 0));
		}

		[Test]
		// ADMIT: ConfigValidationService.ValidateSingle must validate a well-formed ConfigSelection rather than
		// bailing out through the IsValid guard.
		// RCR: ConfigValidationService.cs ValidateSingle — make the `!selection.IsValid` guard unconditional
		// (`return errors;`) → RED (0 errors, not 3). 2026-08-02
		public void ValidateSingle_UsesSelectionConfigId()
		{
			var invalid = new MockValidatableConfigBuilder().Invalid().Build();
			var selection = new ConfigSelection(typeof(MockValidatableConfig), 42, invalid);

			var errors = ConfigValidationService.ValidateSingle(selection);

			Assert.AreEqual(3, errors.Count);
			Assert.IsTrue(errors.All(e => e.ConfigId == 42));
			Assert.IsTrue(errors.All(e => e.ConfigTypeName == nameof(MockValidatableConfig)));
		}
	}
}
