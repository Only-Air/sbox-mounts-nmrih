namespace Source1;

/// <summary>
/// Mounted Source maps are built at runtime: <c>SceneLoader.Load</c> builds a temporary scene, writes it out
/// as a scene file and loads that, so nothing ever bakes <c>navmesh/baked.navdata</c> for them and
/// <see cref="Scene.NavMesh"/> stays empty. Zombies then have nothing to path on.
/// This component is saved with the map scene and builds a navmesh from the world collision once it loads.
/// </summary>
public sealed class SourceMapNavigation : Component
{
	/// <summary>Source NPC hull radius, in inches.</summary>
	[Property] public float AgentRadius { get; set; } = 16f;

	/// <summary>Source NPC hull height, in inches (a standing player is 72).</summary>
	[Property] public float AgentHeight { get; set; } = 72f;

	/// <summary>Tallest step a zombie walks up without jumping.</summary>
	[Property] public float AgentStepSize { get; set; } = 18f;

	/// <summary>Steepest slope a zombie walks up, in degrees.</summary>
	[Property] public float AgentMaxSlope { get; set; } = 45f;

	private bool _built;

	protected override void OnStart()
	{
		BuildNavigation();
	}

	private async void BuildNavigation()
	{
		if ( _built )
			return;

		var navmesh = Scene?.NavMesh;
		if ( navmesh is null )
		{
			Log.Warning( "[nmrih] scene has no navmesh system; zombies will not path on this map" );
			return;
		}

		_built = true;
		navmesh.AgentRadius = AgentRadius;
		navmesh.AgentHeight = AgentHeight;
		navmesh.AgentStepSize = AgentStepSize;
		navmesh.AgentMaxSlope = AgentMaxSlope;
		navmesh.SetDirty();

		try
		{
			var generated = await navmesh.Generate( Scene.PhysicsWorld );
			Log.Info( $"[nmrih] navmesh generated={generated} bounds={navmesh.Bounds} agent={AgentRadius}x{AgentHeight}" );
		}
		catch ( System.Exception e )
		{
			Log.Warning( $"[nmrih] navmesh generation failed: {e}" );
		}
	}
}
