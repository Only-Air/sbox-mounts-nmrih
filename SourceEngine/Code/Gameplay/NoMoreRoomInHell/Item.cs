using System;

namespace Source1.NoMoreRoomInHell;

/// <summary>
/// NMRiH's medical items: bandages, a first aid kit, Phalanx pills and gene therapy.
/// <para>
/// The game keeps them in the weapon slot, not the pickup list: their scripts declare <c>MeleeWeapon 1</c>,
/// <c>clip_size -1</c> and <c>autoswitchto 0</c>, and the item is consumed by using it. So each one is a
/// mounted weapon with an <c>ACT_VM_MEDICAL</c> use sequence instead of a pickup that heals on touch, which is
/// how the retail game plays: pick it up, select it, and attack to use it.
/// </para>
/// <para>
/// The amounts are the game's own hints: bandages restore one sixth of health and a first aid kit one third
/// (<c>Hint_Advanced_Bandages</c>, <c>Hint_Advanced_Medkit</c>). Pills and gene therapy treat infection, which
/// the mount does not model, so they restore a small fraction instead (marked at each prefab).
/// </para>
/// </summary>
public class NmrihItem : Source1.Weapon
{
	/// <summary>Fraction of the user's maximum health this restores, or zero to use <see cref="HealthAmount"/>.</summary>
	[Property] public float HealthFraction { get; set; } = 1f / 6f;

	/// <summary>A flat amount of health, used when <see cref="HealthFraction"/> is zero.</summary>
	[Property] public float HealthAmount { get; set; }

	TimeUntil? _useEnds;
	string _useClip;

	protected override void OnEquipped()
	{
		base.OnEquipped();
		_ = WeaponSetup.ConfigureWeapon( this );
	}

	/// <summary>The item's own <c>ACT_VM_MEDICAL</c> clip is the use, played by the shared viewmodel on attack.</summary>
	internal override string SelectAttackClip( WeaponClips clips ) => UseClip ?? clips?.Fire;

	string UseClip => _useClip ??= NmrihActivities.Find( Setup.ViewModel, NmrihActivities.Medical );

	public override void PrimaryAttack() => BeginUse();

	[Rpc.Host( NetFlags.OwnerOnly )]
	void BeginUse()
	{
		if ( _useEnds.HasValue || IsDeploying || !Inventory.IsValid() || Inventory.ActiveItem != this ) return;
		// The retail game refuses to spend an item that would heal nothing.
		if ( Npcs.HealthOf( Inventory.GameObject ) is not { Health: > 0 } health || health.Health >= health.MaxHealth ) return;

		var clip = UseClip;
		var duration = clip is null ? 0 : WeaponClips.Duration( Setup.ViewModel, clip );
		_useEnds = MathF.Max( 0.5f, duration );
		PlayUse();
	}

	[Rpc.Broadcast( NetFlags.HostOnly )]
	void PlayUse()
	{
		if ( WeaponModel is ViewModel view ) view.OnAttack();
		PostWeaponEvent( WeaponEvents.Attack );
	}

	protected override void OnFixedUpdate()
	{
		base.OnFixedUpdate();
		if ( !Networking.IsHost || _useEnds is not { } ends || ends > 0 ) return;

		_useEnds = null;
		if ( !Inventory.IsValid() || Inventory.ActiveItem != this || Npcs.HealthOf( Inventory.GameObject ) is not { Health: > 0 } health ) return;

		var amount = HealthFraction > 0 ? health.MaxHealth * HealthFraction : HealthAmount;
		health.Health = MathF.Min( health.Health + MathF.Max( 0, amount ), health.MaxHealth );
		Inventory.Remove( this );
	}

	protected override void OnHolstered()
	{
		_useEnds = null;
		base.OnHolstered();
	}
}
