using System;

namespace Source1.NoMoreRoomInHell.Prefabs;

/// <summary>
/// NMRiH's consumables, mounted from the game's own <c>scripts/weapons/item_*.ctx</c> scripts.
/// <para>
/// The item scripts declare themselves weapons (<c>MeleeWeapon 1</c>, no ammo, no auto-switch), and the game
/// picks them up into the weapon slot and uses them with attack, so they are mounted as usable weapons rather
/// than as touch pickups: hold one and attack to treat yourself. Bandages restore <b>one sixth</b> of health
/// and a first aid kit <b>one third</b>, both from the game's own hints; pills and gene therapy treat infection,
/// which the mount does not model, so they restore a small fraction as a stand-in (marked at each prefab).
/// </para>
/// </summary>
[Library]
public static partial class Items
{
	[Entities.Definitions]
	public static IEnumerable<EntityDefinition> All() =>
		// 1/6 of the player's health, Hint_Advanced_Bandages.
		Heal( "item_bandages", "Bandages", "models/items/bandages/v_item_bandages.mdl", "models/items/bandages/item_bandages.mdl", 1f / 6f, "Bandage" )
		// 1/3 of the player's health, Hint_Advanced_Medkit.
		.Concat( Heal( "item_first_aid", "First Aid Kit", "models/items/firstaid/v_item_firstaid.mdl", "models/items/firstaid/item_firstaid.mdl", 1f / 3f, "Medkit" ) )
		// Infection is not modelled; a pill restores a smaller stand-in share of health.
		.Concat( Heal( "item_pills", "Phalanx Pills", "models/items/phalanx/v_item_phalanx.mdl", "models/items/phalanx/item_phalanx.mdl", 0.1f, "Pills" ) )
		.Concat( Heal( "item_gene_therapy", "Gene Therapy", "models/items/genetherapy/v_item_genetherapy.mdl", "models/items/genetherapy/item_genetherapy.mdl", 0.25f, "GeneTherapy" ) );

	static IEnumerable<EntityDefinition> Heal( string ident, string title, string viewModel, string worldModel, float fraction, string useClip ) =>
		EntityPrefab.WeaponSet<NmrihItem>( "nmrih", WeaponBucket.Melee, ident, title, worldModel, viewModel,
			item =>
			{
				item.DisplayName = $"NMRiH {title}";
				item.HoldType = WeaponHolds.Item;
				item.HolsterSequence = "Holster";
				// The scripts carry no ammo and no damage: the item is spent by using it.
				item.UsesAmmo = item.UsableByNpcs = false;
				item.HealthFraction = fraction;
				item.PrimaryDelay = 0.5f;
			},
			configureView: view =>
			{
				view.Idle = "Idle";
				view.Draw = "Draw";
				view.Fire = useClip;
				view.RecoilStages = [];
				// The mount draws NMRiH's own arms on the item viewmodel; a sandbox citizen pair would be retargeted
				// onto the item's rig instead.
				view.ReplaceHands = false;
				// ACT_VM_MEDICAL has to be a graph choice, or the animation graph cannot play the use.
				view.AdditionalActivityPrefix = "ACT_VM_";
			} );
}
