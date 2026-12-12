using System;
using System.IO;

namespace Source1.NoMoreRoomInHell;

/// <summary>
/// No More Room in Hell, mounted from its own Steam installation. Its content is a stock Source 2013
/// layout (VPKs under <c>nmrih/*.vpk</c>), so the Source 1 mount's VPK, MDL, VMT/VTF, BSP and sound
/// conversion applies unchanged, even though the game itself is a modified TF2-derived branch.
/// </summary>
public sealed class Mount : SourceGameMount
{
	public override string Ident => "nmrih";

	public override string Title => "No More Room in Hell";

	public override long AppId => 224260;

	protected override string ContentDirectory => "nmrih";

	/// <summary>NMRiH keeps its weapon scripts in <c>scripts/weapons/</c>, not the usual <c>scripts/</c>.</summary>
	protected override string WeaponScriptPrefix => "scripts/weapons/";

	/// <summary>
	/// NMRiH's game rules return this VICE key for <c>scripts/weapons/*.ctx</c>; every weapon script in the
	/// install is encrypted with it.
	/// </summary>
	protected override string WeaponScriptKey => "lREeeapA";

	/// <summary>
	/// The base class only considers <c>.txt</c> scripts under the prefix unless they are listed as additional
	/// ones; NMRiH ships only <c>.ctx</c> files.
	/// </summary>
	private protected override bool AdditionalWeaponScript( string path ) =>
		path.StartsWith( WeaponScriptPrefix, StringComparison.OrdinalIgnoreCase )
		&& path.EndsWith( ".ctx", StringComparison.OrdinalIgnoreCase );

	/// <summary>
	/// NMRiH keeps ammo in a weight-limited inventory (<c>inv_ammoweight</c>) instead of a per-weapon reserve
	/// cap, and ships no <c>cfg/skill.cfg</c> for the mount to read capacities from. Every ammo type still
	/// needs a mounted resource for weapons to reload, so each one is given its own pickup box size from
	/// <c>scripts/weapons/ammodef/ammoboxes.ctx</c> times a fixed carry multiple.
	/// <para>
	/// The multiple is a stand-in, not a game value: NMRiH's true limits are C++ (gravity/inventory weight),
	/// and no cvar or script exposes them. Weapon damage, clip size, fire rate and box size are all the
	/// game's own numbers.
	/// </para>
	/// </summary>
	private protected override (string Title, int? Capacity) AmmoDefaults( string ammo )
	{
		// Ammo type -> (display name, rounds per pickup box, carry multiple). Box sizes are the game's own.
		var (title, count, multiple) = ammo.ToLowerInvariant() switch
		{
			"9mm" => ("9mm", 10, 8),
			"45acp" => (".45 ACP", 10, 8),
			"357" => (".357 Magnum", 12, 8),
			"12gauge" => ("12 Gauge", 10, 8),
			"22lr" => (".22 LR", 20, 8),
			"308" => (".308", 10, 8),
			"556" => ("5.56mm", 15, 8),
			"762mm" => ("7.62mm", 10, 8),
			"arrow" => ("Arrows", 10, 4),
			"board" => ("Boards", 1, 8),
			"fuel" => ("Fuel", 50, 4),
			"flare" => ("Flares", 4, 4),
			"molotov" => ("Molotovs", 1, 4),
			"grenades" => ("Grenades", 1, 4),
			"tnt" => ("TNT", 1, 4),
			_ => (ammo.ToTitleCase(), (int?)null, 0)
		};

		return (title, multiple == 0 ? null : count * multiple);
	}

	/// <summary>
	/// NMRiH's first-person arms. Its <c>v_</c> weapon models are weapon-only — their meshes carry the gun and
	/// nothing else — while the arms are a model of their own, one per playable character, authored on the same
	/// <c>NMRiH_FPS_Arms_Control</c> skeleton the weapon viewmodels animate. The mount bone-merges the pair onto
	/// the weapon, which is how the retail game shows hands at all; without it every NMRiH weapon is handless.
	/// </summary>
	internal override SourceModelWeaponData CreateWeaponData( VmtParameters script, VmtNode root ) => new WeaponData();

	sealed class WeaponData : SourceModelWeaponData
	{
		internal const string DefaultArms = "models/arms/c_default_arms.mdl";

		internal override string HandsFor( Model wearer ) => ArmsFor( wearer ) ?? DefaultArms;

		/// <summary>
		/// The arms of the character the holder is dressed as, so a server running NMRiH's own survivors gets
		/// their sleeves and gloves: <c>p_badass_s.mdl</c> (an alternate skin) uses <c>c_badass_arms.mdl</c>.
		/// Anything else, including the sandbox citizen, uses the game's own default pair.
		/// </summary>
		static string ArmsFor( Model wearer )
		{
			var name = Path.GetFileNameWithoutExtension( Path.GetFileNameWithoutExtension( wearer?.Name ?? "" ) );
			if ( !name.StartsWith( "p_", StringComparison.OrdinalIgnoreCase ) ) return null;

			name = name[2..];
			if ( name.EndsWith( "_s", StringComparison.OrdinalIgnoreCase ) ) name = name[..^2];
			return name.Length == 0 ? null : $"models/arms/c_{name.ToLowerInvariant()}_arms.mdl";
		}
	}
}
