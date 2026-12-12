using System;

namespace Source1.NoMoreRoomInHell;

/// <summary>
/// NMRiH's own animation activities, read from the mounted models' real sequence tables.
/// <para>
/// The stock Source 1 mount resolves the Half-Life 2 and Counter-Strike activity names its shared viewmodel
/// code knows: <c>ACT_VM_PRIMARYATTACK</c>, <c>ACT_VM_RELOAD</c>, <c>ACT_VM_HITCENTER</c> and
/// <c>ACT_VM_RECOIL1..3</c>. NMRiH's viewmodels carry none of those. They are built on its own
/// <c>NMRiH_FPS_Arms_Control</c> rig and tag their sequences <c>ACT_VM_FIRE</c> / <c>ACT_VM_FIRE_LAST</c> /
/// <c>ACT_VM_RELOAD_NE</c> / <c>ACT_VM_RELOAD_EMPTY</c> for guns, <c>ACT_VM_ATTACK_QUICK</c> and
/// <c>ACT_VM_ATTACK_CHARGE_*</c> for swung weapons, and <c>ACT_VM_MEDICAL</c> for the medical items.
/// </para>
/// <para>
/// Resolving by activity rather than by clip name matters because the names differ between weapons: the
/// crowbar's quick attack is <c>Attack_Quick_2</c>, the fire axe's is <c>Attack_Quick_1</c>, and the fists
/// carry both.
/// </para>
/// </summary>
static class NmrihActivities
{
	internal const string Fire = "ACT_VM_FIRE";
	internal const string FireLast = "ACT_VM_FIRE_LAST";
	internal const string FireDry = "ACT_VM_FIRE_DRY";
	internal const string DrawDry = "ACT_VM_DRAW_DRY";
	internal const string Reload = "ACT_VM_RELOAD_NE";
	internal const string ReloadEmpty = "ACT_VM_RELOAD_EMPTY";
	/// <summary>Iron sights: NMRiH aims by posing the viewmodel, not by zooming the camera, so the sights need
	/// the raise, hold, fire and lower sequences of the same activity set.</summary>
	internal const string IronIdle = "ACT_VM_IRON_IDLE";
	internal const string IronIdleDry = "ACT_VM_IRON_IDLE_DRY";
	internal const string IronFire = "ACT_VM_IRON_FIRE";
	internal const string IronFireLast = "ACT_VM_IRON_FIRE_LAST";
	internal const string IronRaise = "ACT_VM_IDLE_TO_IRON";
	internal const string IronLower = "ACT_VM_IRON_TO_IDLE";
	internal const string QuickAttack = "ACT_VM_ATTACK_QUICK";
	internal const string ChargeBegin = "ACT_VM_ATTACK_CHARGE_BEGIN";
	internal const string ChargeIdle = "ACT_VM_ATTACK_CHARGE_IDLE";
	internal const string ChargeEnd = "ACT_VM_ATTACK_CHARGE_END";
	internal const string Medical = "ACT_VM_MEDICAL";

	/// <summary>The best weighted clip for an activity, or <paramref name="fallback"/> when the model has none.</summary>
	internal static string Find( Model model, string activity, string fallback = null )
	{
		var clips = Variants( model, activity );
		return clips.Length > 0 ? clips[0] : fallback;
	}

	/// <summary>
	/// A clip for an activity chosen among its variants by their Source activity weights, the way the game varies
	/// its shots (an M16's <c>fire1</c>..<c>fire3</c>) and its swings (the fists' two quick attacks). Null when the
	/// model has none.
	/// </summary>
	internal static string Pick( Model model, string activity )
	{
		var clips = Variants( model, activity );
		if ( clips.Length <= 1 ) return clips.FirstOrDefault();

		var sequences = ModelSequences.Of( model );
		var total = 0;
		foreach ( var clip in clips ) total += Math.Abs( sequences.Get( clip )?.ActivityWeight ?? 1 );
		if ( total <= 0 ) return clips[Game.Random.Int( 0, clips.Length - 1 )];

		var choice = Game.Random.Int( 0, total - 1 );
		foreach ( var clip in clips )
		{
			choice -= Math.Abs( sequences.Get( clip )?.ActivityWeight ?? 1 );
			if ( choice < 0 ) return clip;
		}

		return clips[0];
	}

	/// <summary>
	/// Every clip that plays an activity, its highest weighted first, as Source chooses among the variants of an
	/// attack. Empty when the model has no such sequence or the sequence has no animation.
	/// </summary>
	internal static string[] Variants( Model model, string activity )
	{
		if ( !model.IsValid() || model.IsError || string.IsNullOrEmpty( activity ) ) return [];

		var animations = ModelClips.Of( model );
		var found = new List<SourceModelSequenceData>();
		foreach ( var sequence in ModelSequences.Of( model ).All )
		{
			if ( sequence.Delta || !string.Equals( sequence.Activity, activity, StringComparison.OrdinalIgnoreCase ) ) continue;
			if ( !animations.ContainsKey( sequence.Name ) ) continue;
			found.Add( sequence );
		}

		return [.. found.OrderByDescending( x => x.ActivityModifiers is { Length: > 0 } )
			.ThenByDescending( x => x.ActivityWeight ).Select( x => x.Name )];
	}
}
