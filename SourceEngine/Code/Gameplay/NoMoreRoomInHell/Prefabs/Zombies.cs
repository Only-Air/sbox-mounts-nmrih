namespace Source1.NoMoreRoomInHell.Prefabs;

using System;

/// <summary>
/// NMRiH's infected, three kinds for every model: the shambler, the runner and the crawler.
/// <para>
/// The game rolls a kind per spawn (<c>sv_zombie_shambler_crawler_chance</c>, <c>sv_max_runner_chance</c>,
/// <c>ov_runner_chance</c>, all 0 by default) and swaps the animations, the pace and the health; here each
/// kind is its own prefab, so a mapper or a game mode picks it directly.
/// </para>
/// <para>
/// Health, damage and reach are the game's own cvar defaults: <c>sv_zombie_health</c> 500,
/// <c>sv_zombie_dmg_onehand</c> 15, <c>sv_zombie_reach</c> 44, <c>sv_zombie_crawler_health</c> 50,
/// <c>sv_runner_dmg_onehand</c> 20. Runners keep the 500 health because
/// <c>sv_runner_health_fraction</c> is 0, which disables the scaling.
/// </para>
/// </summary>
[Library]
public static class Zombies
{
	enum Kind { Shambler, Runner, Crawler }

	// The first eight are the hardcoded shambler pool (sv_zombie_models); the rest are the other
	// character, runner and story models shipped under models/nmr_zombie/.
	static readonly (string Key, string Title, string Model)[] Models =
	[
		( "berny", "Berny", "models/nmr_zombie/berny.mdl" ),
		( "casual", "Casual", "models/nmr_zombie/casual_02.mdl" ),
		( "herby", "Herby", "models/nmr_zombie/herby.mdl" ),
		( "jogger", "Jogger", "models/nmr_zombie/jogger.mdl" ),
		( "julie", "Julie", "models/nmr_zombie/julie.mdl" ),
		( "maxx", "Maxx", "models/nmr_zombie/maxx.mdl" ),
		( "office", "Office Zombie", "models/nmr_zombie/officezom.mdl" ),
		( "tammy", "Tammy", "models/nmr_zombie/tammy.mdl" ),
		( "bateman", "Bateman", "models/nmr_zombie/bateman_infected.mdl" ),
		( "butcher", "Butcher", "models/nmr_zombie/butcher_infected.mdl" ),
		( "jive", "Jive", "models/nmr_zombie/jive_infected.mdl" ),
		( "lisa", "Lisa", "models/nmr_zombie/lisa.mdl" ),
		( "roje", "Roje", "models/nmr_zombie/roje_infected.mdl" ),
		( "toby", "Toby", "models/nmr_zombie/toby.mdl" ),
		( "wally", "Wally", "models/nmr_zombie/wally_infected.mdl" ),
		( "badass", "Infected Badass", "models/nmr_zombie/badass_infected.mdl" ),
		( "molotov", "Molotov", "models/nmr_zombie/molotov_infected.mdl" ),
		( "national_guard", "Infected National Guard", "models/nmr_zombie/national_guard.mdl" ),
		( "kid_boy", "Infected Kid", "models/nmr_zombie/zombiekid_boy.mdl" ),
		( "kid_girl", "Infected Girl", "models/nmr_zombie/zombiekid_girl.mdl" ),
		( "runner", "Runner", "models/nmr_zombie/runner.mdl" ),
		( "hunter", "Hunter", "models/nmr_zombie/hunter_infected.mdl" )
	];

	[Entities.Definitions]
	public static IEnumerable<EntityDefinition> All()
	{
		foreach ( var model in Models )
		{
			foreach ( var kind in Enum.GetValues<Kind>() )
			{
				// The infected kids are runners only: NMRiH's child models are picked for runner spawns
				// (ov_runner_kid_chance) and never shamble or crawl.
				if ( model.Key is "kid_boy" or "kid_girl" && kind != Kind.Runner )
					continue;

				yield return Definition( model, kind );
			}
		}
	}

	static EntityDefinition Definition( (string Key, string Title, string Model) model, Kind kind ) =>
		new( "nmrih", EntityKind.Npc, $"zombie_{model.Key}_{kind.ToString().ToLowerInvariant()}",
			$"{model.Title} ({kind})", model.Model, "idle" )
		{
			Build = p => Configure( p, kind )
		};

	static void Configure( EntityPrefab p, Kind kind )
	{
		var crawler = kind == Kind.Crawler;
		var runner = kind == Kind.Runner;

		// A crawler is a different NPC type: its locomotion clips are the model's crawl activities.
		CreatureNpc npc = crawler ? p.Npc<NmrihCrawler>() : p.Npc<CreatureNpc>();
		p.Navigation( height: crawler ? 32 : 72, radius: 18 );

		// Sequence-name fallbacks; the activities the model really resolves are ACT_IDLE/ACT_WALK/ACT_RUN,
		// and the crawler's are ACT_CRAWL_IDLE/ACT_CRAWL.
		npc.Idle = crawler ? "crawlidle" : "idle";
		npc.Move = crawler ? "crawl" : "walk";

		// Fallbacks only for the walker: the pace comes from the walk clip's own ground speed, which is
		// where NMRiH's slow shamble lives. A runner is paced by ACT_RUN, a crawler by ACT_CRAWL.
		npc.MoveSpeed = runner ? 190 : crawler ? 26 : 45;

		// sv_zombie_reach 44, sv_zombie_dmg_onehand 15, sv_runner_dmg_onehand 20.
		npc.AttackRange = 44;
		npc.MeleeRange = 44;
		npc.MeleeHullHalfSize = new Vector3( 13 );
		npc.AttackDamage = runner ? 20 : 15;
		npc.AttackDelay = 0.3f;
		npc.AttackInterval = 1.2f;
		npc.EyeHeight = crawler ? 22 : 57.6f;
		npc.Voice = "Zombie";

		// sv_zombie_health 500, sv_zombie_crawler_health 50.
		npc.MaxHealth = npc.Health = crawler ? 50 : 500;

		// Only the shambler has the charge/brake/dawdle schedule; a runner simply sprints the chase.
		if ( kind == Kind.Shambler )
			p.Root.AddComponent<NmrihShambler>();

		p.Box( 26, crawler ? 32 : 72 );
	}
}
