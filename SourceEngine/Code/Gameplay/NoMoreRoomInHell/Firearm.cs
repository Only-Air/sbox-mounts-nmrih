using System;

namespace Source1.NoMoreRoomInHell;

/// <summary>
/// NMRiH's bullet weapons. The generic Source <see cref="BulletWeapon"/> carries everything the script
/// provides (damage, headshot damage, clip, ammo, fire rate, spread) and its own crosshair; this subclass is
/// the per-game type the weapon prefabs name, so NMRiH's weapons stay distinguishable from other mounts'.
/// <para>
/// It resolves the viewmodel clips from NMRiH's own activity table. The shared viewmodel code asks for the
/// Half-Life 2 names and NMRiH has none of them: the game tags its sequences <c>ACT_VM_FIRE</c>,
/// <c>ACT_VM_FIRE_LAST</c>, <c>ACT_VM_RELOAD_NE</c>, <c>ACT_VM_IDLE_DRY</c>, <c>ACT_VM_DRAW_DRY</c> and the
/// iron-sight set <c>ACT_VM_IDLE_TO_IRON</c> / <c>ACT_VM_IRON_IDLE</c> / <c>ACT_VM_IRON_FIRE</c>. Clip names
/// differ per weapon (the 1911's shot is <c>Fire</c>, the shotgun's is <c>fire1</c>), so resolving by activity
/// gets all of them right.
/// </para>
/// <para>
/// Aiming has two shapes, as in the game. An ordinary gun is aimed by posing its own iron sights: the aim button
/// raises <c>ACT_VM_IDLE_TO_IRON</c>, holds <c>ACT_VM_IRON_IDLE</c>, fires <c>ACT_VM_IRON_FIRE</c> and lowers
/// <c>ACT_VM_IRON_TO_IDLE</c>, with no camera zoom. A scoped gun (NMRiH only ships one, the Sako 85) looks
/// through its scope instead: the viewmodel and hands are hidden and the camera zooms to the game's own
/// <c>sv_sniper_zoom</c> field of view, with a black surround drawn around the lens. Posing the viewmodel for a
/// scoped gun would put its scope tube straight into the eye and block the screen, which is what it did before.
/// </para>
/// </summary>
public class Firearm : BulletWeapon
{
	/// <summary>
	/// The weapon looks through a scope rather than over iron sights: aiming zooms and draws the scope overlay.
	/// Set by the prefab for the weapons the game's own name calls scoped.
	/// </summary>
	[Property] public bool Scoped { get; set; }

	bool _aiming;
	Model _ironModel;
	bool _hasIrons;
	string _ironIdle, _ironRaise, _ironLower;

	/// <summary>Held with the sights up, or looking through the scope.</summary>
	internal bool Aiming => _aiming;

	/// <summary>Whether this weapon's model carries the iron-sight sequences, so aiming can do something.</summary>
	internal bool HasIrons => _hasIrons;

	/// <summary>Looking through the scope now: only the owning player in first person sees it.</summary>
	bool ShowScope => Scoped && _aiming && HasOwner && !Owner.ThirdPerson && !IsProxy;

	void ResolveIrons()
	{
		var model = Setup.ViewModel;
		if ( model == _ironModel ) return;

		_ironModel = model;
		_hasIrons = false;
		_ironIdle = _ironRaise = _ironLower = null;
		if ( !model.IsValid() || model.IsError ) return;

		_ironIdle = NmrihActivities.Find( model, NmrihActivities.IronIdle );
		_hasIrons = _ironIdle is not null;
		_ironRaise = NmrihActivities.Find( model, NmrihActivities.IronRaise );
		_ironLower = NmrihActivities.Find( model, NmrihActivities.IronLower );
	}

	/// <summary>Raise or lower the sights, playing the game's own transition sequence. Called with the aim input.</summary>
	internal void SetAiming( bool aiming )
	{
		ResolveIrons();
		if ( !HasOwner || IsProxy || IsReloading || IsDeploying ) aiming = false;
		if ( Scoped )
		{
			// The scoped gun is aimed through the scope, not by posing the viewmodel: no iron clips here.
			if ( _aiming == aiming ) return;
			_aiming = aiming;
			SetZoom( aiming ? 1 : 0 );
			return;
		}

		if ( !_hasIrons ) aiming = false;
		if ( _aiming == aiming ) return;

		_aiming = aiming;
		var clip = aiming ? _ironRaise : _ironLower;
		if ( clip is not null && WeaponModel is ViewModel view ) view.PlaySequence( clip );
	}

	/// <summary>Debug: hold the sights or scope up without touching the mouse, for screenshots and pose checks.</summary>
	[ConVar( "nmrih_debug_aim", Help = "Hold NMRiH aiming up on every weapon, for checking the aiming poses." )]
	public static bool DebugAim { get; set; }

	protected override void OnControl()
	{
		base.OnControl();
		if ( !HasOwner || IsProxy ) return;

		// Polled rather than read from the press: the aim has to stay up across the frames the engine spends
		// deploying or reloading, and a released button is simply the next poll.
		SetAiming( DebugAim || Input.Down( "attack2" ) );
		if ( IsReloading || IsDeploying ) SetAiming( false );
	}

	protected override void OnUpdate()
	{
		base.OnUpdate();
		if ( !Scoped ) return;

		// Counter-Strike's convention the mount already honours: the viewmodel and hands stay out of the way
		// while a scope is up.
		if ( ViewModel.IsValid() ) ViewModel.Tags.Set( "sniper_scoped", ShowScope );
	}

	protected override void OnHolstered()
	{
		if ( Scoped ) SetZoom( 0 );
		_aiming = false;
		base.OnHolstered();
	}

	internal override string SelectAttackClip( WeaponClips clips )
	{
		ResolveIrons();
		var model = Setup.ViewModel;

		// The round is spent before the viewmodel plays, so an empty clip here is the last round of the magazine.
		// A scoped gun's viewmodel is hidden behind the scope, so it keeps its ordinary shot.
		if ( _aiming && !Scoped )
		{
			var iron = Clip1 <= 0 ? NmrihActivities.Find( model, NmrihActivities.IronFireLast ) : null;
			iron ??= NmrihActivities.Pick( model, NmrihActivities.IronFire );
			if ( iron is not null ) return iron;
		}

		if ( Clip1 <= 0 && NmrihActivities.Find( model, NmrihActivities.FireLast ) is { } last )
			return last;

		// The bow and the flare gun only carry the iron-sight shot, and the flare gun only the stock activity.
		return NmrihActivities.Pick( model, NmrihActivities.Fire )
			?? NmrihActivities.Pick( model, NmrihActivities.IronFire )
			?? clips?.Fire;
	}

	/// <summary>A spent magazine is drawn with the dry variant (<c>ACT_VM_DRAW_DRY</c>).</summary>
	internal override string SelectDrawClip()
	{
		var model = Setup.ViewModel;
		if ( Clip1 <= 0 && NmrihActivities.Find( model, NmrihActivities.DrawDry ) is { } dry ) return dry;
		return null;
	}

	/// <summary>An empty gun idles with its dry sequence, and iron sights hold the dry iron idle.</summary>
	internal override string SelectIdleClip( WeaponClips clips )
	{
		ResolveIrons();
		var model = Setup.ViewModel;
		if ( _aiming && !Scoped )
			return Clip1 <= 0 ? NmrihActivities.Find( model, NmrihActivities.IronIdleDry ) ?? _ironIdle : _ironIdle;
		return Clip1 <= 0 ? NmrihActivities.Find( model, "ACT_VM_IDLE_DRY" ) : null;
	}

	/// <summary>
	/// NMRiH's magazine reload is <c>ACT_VM_RELOAD_NE</c>; the bow, which reloads a single arrow, keeps
	/// <c>ACT_VM_RELOAD</c>. A shell-by-shell shotgun is incremental, so it plays its own start/insert/end clips.
	/// </summary>
	internal override string SelectReloadClip()
	{
		// A shell-by-shell weapon opens, inserts and closes with its own clips: leave those to the shared code.
		if ( IncrementalReloading || Clip1 <= 0 ) return null;
		var model = Setup.ViewModel;
		return NmrihActivities.Find( model, NmrihActivities.Reload ) ?? NmrihActivities.Find( model, "ACT_VM_RELOAD" );
	}

	/// <summary>The sights are the aiming reticle: no crosshair while they are up or the scope is.</summary>
	public override void DrawCrosshair( Painter painter, Vector2 center )
	{
		if ( _aiming ) return;
		base.DrawCrosshair( painter, center );
	}

	/// <summary>
	/// Draws the scope while the scope is up: a round lens mask over the zoomed view, with a cross reticle.
	/// The magnification comes from <see cref="BulletWeapon.ModifyCamera"/>.
	/// </summary>
	public override void DrawHud( Painter painter, Vector2 crosshair )
	{
		base.DrawHud( painter, crosshair );
		if ( !ShowScope || !Scene.Camera.IsValid() ) return;

		var screen = Scene.Camera.ScreenRect.Size;
		if ( screen.x <= 0 || screen.y <= 0 ) return;

		var radii = new Painter.CornerRadii();
		var side = MathF.Min( screen.x, screen.y );
		var lens = new Rect( (screen.x - side) * 0.5f, (screen.y - side) * 0.5f, side, side );

		using var scope = painter.Scope();
		// The bars outside the square lens window, then the round mask inside it.
		painter.Fill = Color.Black;
		painter.Rect( new Rect( 0, 0, screen.x, lens.Top ), radii );
		painter.Rect( new Rect( 0, lens.Bottom, screen.x, screen.y - lens.Bottom ), radii );
		painter.Rect( new Rect( 0, lens.Top, lens.Left, side ), radii );
		painter.Rect( new Rect( lens.Right, lens.Top, screen.x - lens.Right, side ), radii );
		painter.Texture( ScopeMask(), lens, Color.White );

		// A plain cross reticle: the game's own scope texture is a shader mask, not something a painter can show.
		var centre = screen * 0.5f;
		painter.Fill = Color.White;
		painter.Rect( new Rect( centre.x - 1, centre.y - 12, 2, 24 ), radii );
		painter.Rect( new Rect( centre.x - 12, centre.y - 1, 24, 2 ), radii );
	}

	static Texture _scopeMask;

	/// <summary>
	/// The round scope mask: opaque black outside the lens, clear inside, feathered by two pixels. Built once,
	/// because NMRiH's own <c>material/overlays/scope</c> texture is a Source scope-shader mask that draws
	/// nothing through a 2D painter.
	/// </summary>
	static Texture ScopeMask()
	{
		if ( _scopeMask is { IsValid: true } ) return _scopeMask;

		const int size = 512;
		var pixels = new byte[size * size * 4];
		var half = size * 0.5f;
		var radius = half - 8f;
		for ( var y = 0; y < size; y++ )
		{
			for ( var x = 0; x < size; x++ )
			{
				var dx = x + 0.5f - half;
				var dy = y + 0.5f - half;
				var distance = MathF.Sqrt( dx * dx + dy * dy );
				var alpha = Math.Clamp( ( distance - radius ) * 0.5f, 0f, 1f );
				var index = ( y * size + x ) * 4;
				pixels[index + 3] = (byte)( alpha * 255 );
			}
		}

		_scopeMask = Texture.Create( size, size, ImageFormat.RGBA8888 ).WithData( pixels ).Finish();
		return _scopeMask;
	}
}
