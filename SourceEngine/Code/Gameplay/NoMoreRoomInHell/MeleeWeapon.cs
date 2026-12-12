using System;

namespace Source1.NoMoreRoomInHell;

/// <summary>
/// NMRiH's swung weapons: crowbars, blades, bats and the tools.
/// <para>
/// The stock melee viewmodel code looks for <c>ACT_VM_HITCENTER</c> and <c>ACT_VM_MISSCENTER</c> and finds
/// neither, so it falls through to the viewmodel's <c>Fire</c> clip name, which these models do not have
/// either. NMRiH tags its swings <c>ACT_VM_ATTACK_QUICK</c> for a tap and <c>ACT_VM_ATTACK_CHARGE_BEGIN</c> /
/// <c>_IDLE</c> / <c>_END</c> for a held one, spread over per-weapon clip names such as <c>Attack_Quick_1</c>
/// and <c>Attack_Quick_2</c>, so every clip is resolved from the model.
/// </para>
/// <para>
/// The attack chain is the game's own: tapping swings straight away, holding draws the weapon back through the
/// charge intro into its charge loop, and releasing plays the charge's swing, which hits harder. No stamina
/// cost is modelled (NMRiH charges it against its own stamina pool).
/// </para>
/// </summary>
public class NmrihMelee : Source1.MeleeWeapon
{
	/// <summary>How long the button must be held before the charge starts, as NMRiH does.</summary>
	[Property] public float ChargeHoldTime { get; set; } = 0.25f;

	/// <summary>How much harder the charged swing hits. Tuned: NMRiH's multiplier lives in its C++ weapon code.</summary>
	[Property] public float ChargedDamageScale { get; set; } = 2f;

	/// <summary>Seconds from the swing starting to the trace that lands it, so the impact matches the animation.</summary>
	[Property] public float ContactDelay { get; set; } = 0.18f;

	/// <summary>The same, for the heavier charged swing.</summary>
	[Property] public float ChargedContactDelay { get; set; } = 0.32f;

	TimeUntil? _contact;
	TimeSince? _held;
	bool _charging, _loop, _charged;
	Model _clipsModel;
	string _quick, _chargeBegin, _chargeIdle, _chargeEnd;

	/// <summary>While the weapon is drawn back its charge loop owns the viewmodel, so it must not fall back to idle.</summary>
	internal override bool ShouldPlayIdle => !_charging && base.ShouldPlayIdle;

	void ResolveClips()
	{
		var model = Setup.ViewModel;
		if ( model == _clipsModel ) return;

		_clipsModel = model;
		_quick = NmrihActivities.Find( model, NmrihActivities.QuickAttack );
		_chargeBegin = NmrihActivities.Find( model, NmrihActivities.ChargeBegin );
		_chargeIdle = NmrihActivities.Find( model, NmrihActivities.ChargeIdle );
		_chargeEnd = NmrihActivities.Find( model, NmrihActivities.ChargeEnd );
	}

	/// <summary>
	/// The swing that a fire request starts: a tap swings the quick attack at once, a hold waits to be released
	/// into the charged swing (see <see cref="Think"/>). The hit itself lands <see cref="ContactDelay"/> later.
	/// </summary>
	public override void PrimaryAttack()
	{
		ResolveClips();
		if ( _contact.HasValue ) return;

		if ( _chargeBegin is null || !HasOwner )
		{
			Swing( false );
			return;
		}

		_held ??= 0;
	}

	protected override void Think()
	{
		base.Think();
		if ( _held is { } held )
		{
			var intro = _charging ? WeaponClips.Duration( Setup.ViewModel, _chargeBegin ) : 0;
			if ( !Input.Down( "attack1" ) && (!_charging || held >= ChargeHoldTime + MathF.Max( PrimaryDelay, intro )) )
				Swing( _charging );
			else if ( !_charging && held >= ChargeHoldTime )
			{
				_charging = true;
				ChargeClip( _chargeBegin );
			}
			else if ( _charging && !_loop && Input.Down( "attack1" ) && held >= ChargeHoldTime + intro )
			{
				_loop = true;
				ChargeClip( _chargeIdle );
			}
		}

		if ( _contact is not { } delay || delay > 0 ) return;

		_contact = null;
		var hit = TraceSwing( AimRay );
		if ( !hit.Hit ) return;

		var damage = _charged ? Damage * ChargedDamageScale : Damage;
		MeleeHit( hit, damage, damage * DamageForce.ImpulsePerDamage, ContactSound( hit.GameObject ) );
	}

	[Rpc.Broadcast( NetFlags.OwnerOnly )]
	void ChargeClip( string clip )
	{
		if ( clip is not null && WeaponModel is ViewModel view ) view.PlaySequence( clip );
	}

	void Swing( bool charged )
	{
		ResolveClips();
		var aim = AimRay;
		var clip = charged ? _chargeEnd : _quick;
		_charged = charged;
		_contact = charged ? ChargedContactDelay : ContactDelay;
		_held = null;
		_charging = _loop = false;

		// The swing sequence plays through the viewmodel's melee path, which also marks the attack on the network;
		// the script's single_shot role is the swipe itself (NMRiH's melee_hit / melee_hit_world play on impact).
		MeleeSwingEffects( aim.Position, aim.Project( Range ), alternate: false, playSound: true, clip: clip, missSound: "single_shot" );

		var duration = clip is null ? 0 : WeaponClips.Duration( Setup.ViewModel, clip );
		SetNextFire( duration > 0 ? duration : PrimaryDelay );
	}

	internal static string ContactSound( GameObject target ) => Npcs.IsCharacter( target ) ? "melee_hit" : "melee_hit_world";

	protected override void OnHolstered()
	{
		_contact = null;
		_held = null;
		_charging = _loop = false;
		base.OnHolstered();
	}
}
