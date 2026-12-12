using System;

namespace Source1.NoMoreRoomInHell.Prefabs;

/// <summary>
/// NMRiH's weapons, registered from the game's own weapon scripts.
/// <para>
/// The numbers are not retyped here: <c>Mount</c> decrypts <c>scripts/weapons/*.ctx</c> with NMRiH's VICE key
/// and the base mount parses them, so <c>WeaponSetup</c> applies the script's damage, headshot damage, clip
/// size, ammo type, fire rate and weight to these prefabs when they become live. This file only supplies what
/// the script does not: the prefab identity, the display name (from the game's own localization tokens), the
/// weapon class each script belongs to, and the viewmodel clip names its own animation code resolves by activity.
/// </para>
/// </summary>
[Library]
public static partial class Weapons
{
	/// <summary>
	/// NMRiH's fully automatic weapons. The script format has no automatic flag — the game's C++ weapon
	/// classes decide — so this list is read from the game's own weapon behaviour and is the one part of
	/// the mapping that is inferred rather than parsed.
	/// </summary>
	static readonly HashSet<string> Automatic = new( StringComparer.OrdinalIgnoreCase )
	{
		"fa_mac10", "fa_m16a4", "fa_m16a4_carryhandle", "fa_mp5a3", "fa_cz858"
	};

	/// <summary>
	/// NMRiH's own scope field of view: the game registers <c>sv_sniper_zoom</c> with a default of 30 for its
	/// sniper rifles, which is what a scoped weapon's lens magnifies to.
	/// </summary>
	const float SniperZoom = 30;

	/// <summary>
	/// The weapons that aim through an optic rather than over iron sights.
	/// <para>
	/// NMRiH names the Sako 85's scoped variant in its own localisation ("Sako 85 (Scoped)" beside "Sako 85
	/// (Ironsights)"). The M16A4 is the only model whose materials carry a scope lens
	/// (<c>materials/models/weapons/fa_m16a4/scope_rt</c>). The JAE-700 ships in one form only and that form is
	/// the scoped sniper rifle — it has no un-scoped variant, and its viewmodel reuses the Sako's scope texture
	/// (<c>materials/models/weapons/fa_sako85/v_fa_sako85_d</c>). Everything else, the Sako's ironsight variant
	/// and the carry-handle M16 included, uses its iron sights.
	/// </para>
	/// </summary>
	static readonly HashSet<string> OpticWeapons = new( StringComparer.OrdinalIgnoreCase ) { "fa_m16a4", "fa_jae700" };

	[Entities.Definitions]
	public static IEnumerable<EntityDefinition> All()
	{
		foreach ( var entry in Entries )
		{
			foreach ( var definition in Build( entry ) )
				yield return definition;
		}
	}

	static IEnumerable<EntityDefinition> Build( Entry entry ) => entry.Kind switch
	{
		Kind.Melee => Set<NmrihMelee>( entry ),
		Kind.Grenade => Set<ProjectileWeapon>( entry ),
		// Shotguns differ only in the script's pellet count (Bullets), which the script path already applies.
		_ => Set<Firearm>( entry )
	};

	static IEnumerable<EntityDefinition> Set<T>( Entry entry ) where T : Weapon, new() =>
		// The view and world models are the script's own paths, which is how the base mount finds the script
		// again at runtime (FindWeaponScript matches on them) and how the source MDLs are converted.
		EntityPrefab.WeaponSet<T>( "nmrih", Slot( entry ), entry.Ident, entry.Title, entry.WorldModel, entry.ViewModel,
			weapon => Configure( weapon, entry ), configureView: view => ConfigureView( view, entry ), fallback: entry.WorldModel );

	/// <summary>
	/// NMRiH's numbered buckets are its own: 0 and 1 are the melee slot (fists, crowbars, blades, and the medical
	/// items the scripts also put there), 2 is the sidearm slot (pistols and SMGs), 3 the first long-gun slot
	/// (shotguns and the lever action), 4 the second (rifles and the bow), 5 throwables. The sandbox weapon bar
	/// numbers its buckets differently — melee, sidearm, primary, shotgun/precision, explosive — so the script
	/// number cannot be cast straight across.
	/// </summary>
	static WeaponBucket Slot( Entry entry ) => entry.Bucket switch
	{
		<= 1 => WeaponBucket.Melee,
		2 => WeaponBucket.Sidearm,
		3 => WeaponBucket.ShotgunOrPrecision,
		4 => WeaponBucket.Primary,
		_ => WeaponBucket.Explosive
	};

	static void Configure( Weapon weapon, Entry entry )
	{
		weapon.DisplayName = $"NMRiH {entry.Title}";
		weapon.HoldType = entry.Kind switch
		{
			Kind.Melee => WeaponHolds.Melee,
			Kind.Grenade => WeaponHolds.Throwable,
			_ => (WeaponBucket)entry.Bucket is WeaponBucket.Sidearm ? WeaponHolds.Pistol : WeaponHolds.Rifle
		};
		// NMRiH plays the weapon's own put-away sequence when it is holstered to empty hands.
		weapon.HolsterSequence = "Holster";

		if ( weapon is ProjectileWeapon projectile )
		{
			// exp_grenade / exp_molotov / exp_tnt are thrown, fuse-lit explosives; the world model is the
			// object that flies.
			projectile.Kind = Projectile.Kinds.Grenade;
			projectile.ProjectileModel = entry.WorldModel;
			return;
		}

		if ( weapon is Firearm firearm )
		{
			firearm.PrimaryAutomatic = Automatic.Contains( entry.Ident );
			firearm.Npc = firearm.Npc with { MinRange = 65, MaxRange = 2048 };
			// A weapon with glass is aimed through its lens: zoomed, viewmodel hidden, round scope mask. The
			// zoom is NMRiH's sv_sniper_zoom.
			if ( entry.Title.Contains( "Scoped", StringComparison.OrdinalIgnoreCase ) || OpticWeapons.Contains( entry.Ident ) )
			{
				firearm.Scoped = true;
				firearm.ZoomLevels = [SniperZoom];
			}
		}

		if ( weapon is Source1.MeleeWeapon melee )
			melee.Npc = melee.Npc with { MinRange = 0, MaxRange = 75 };
	}

	/// <summary>
	/// The fallback clip names. The shared viewmodel code looks for the Half-Life 2 activities and finds none of
	/// them in an NMRiH model, so these are its next best guess: the clip names NMRiH's own weapons use, which
	/// <see cref="Firearm"/> and <see cref="NmrihMelee"/> then refine by reading the model's activity table.
	/// </summary>
	static void ConfigureView( ViewModel view, Entry entry )
	{
		view.Idle = "Idle";
		view.Draw = "Draw";
		view.Fire = entry.Kind == Kind.Melee ? "Attack_Quick_1" : "Fire";
		view.LastShot = "Fire_Last";
		view.DryFire = "Fire_Empty";
		view.Reload = "Reload_NE";
		// ACT_VM_RELOAD_EMPTY is the game's own spent-magazine reload; ACT_VM_RECOIL* does not exist.
		view.UseEmptyReload = true;
		view.RecoilStages = [];
		view.EmptyIdle = "Idle_empty";
		// NMRiH's hands are its own model the mount bone-merges on, not sandbox arms retargeted onto the weapon.
		view.ReplaceHands = false;
		// The swings, the iron sights, the dry poses and the flashlight poses are all ACT_VM_* sequences. The
		// viewmodel's animation graph can only play a clip it was built with, and the shared code builds it from
		// the Half-Life 2 activity names, so every one of them has to be offered as a choice.
		view.AdditionalActivityPrefix = "ACT_VM_";
	}
}
