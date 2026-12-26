using System.Text.Json.Nodes;
using RESessionSheet.Domain.Model;

namespace RESessionSheet.Domain.Serialization.SchemaMigrations;

/// <summary>
/// Runs sequential MigrateVxToVx+1 steps over the raw JSON to bring an older save up to the
/// current schema before typed deserialization.
/// </summary>
public static class SchemaMigrator
{
	public static JsonNode Migrate(JsonNode root, int fromVersion)
	{
		if (fromVersion > CharacterFile.CurrentSchemaVersion)
		{
			throw new InvalidOperationException(
				$"Character file schema version {fromVersion} is newer than this app supports ({CharacterFile.CurrentSchemaVersion}).");
		}

		if (fromVersion < 2)
		{
			MigrateV1ToV2(root);
		}

		return root;
	}

	/// <summary>
	/// V1 -> V2: the Enigmas skill was renamed Persuasion. Virtues, Backgrounds, and the old flat
	/// Health.BonusHpFromArmor field were all dropped in the same version bump, but those need no
	/// explicit migration - System.Text.Json silently ignores JSON properties that no longer exist
	/// on the target type, so old saves just lose that stale data on next save rather than failing
	/// to load. The skill rename is the one change that would otherwise throw (an unrecognized
	/// "enigmas" key against the SkillId enum), so it's the only step handled here.
	/// </summary>
	private static void MigrateV1ToV2(JsonNode root)
	{
		if (root["sheet"]?["skills"]?["entries"] is not JsonObject entries || !entries.ContainsKey("enigmas"))
		{
			return;
		}

		JsonNode? enigmasEntry = entries["enigmas"];
		entries.Remove("enigmas");
		if (enigmasEntry != null)
		{
			entries["persuasion"] = enigmasEntry;
		}
	}
}
