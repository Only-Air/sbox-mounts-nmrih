namespace Source1.NoMoreRoomInHell;

/// <summary>
/// Port of the chase/charge/dawdle shape of <c>CNMRiH_BaseZombie</c>, reconstructed from the shipped
/// <c>server.dll</c> (schedule table, cvars and model activities; see <c>RE_FINDINGS.md</c> at the repo root).
/// A shambler walks at its ACT_WALK clip's ground speed, charges at ACT_RUN pace, and brakes hard when the
/// charged target has stepped more than <c>sv_zombie_charge_reset_tol</c> from the charge's last known point.
/// </summary>
[Title( "NMRiH Shambler" )]
[Category( "Source 1" )]
public sealed class NmrihShambler : CreatureBehaviour
{
	/// <summary><c>sv_zombie_charge_reset_tol</c>: player movement that makes a charge count as failed.</summary>
	public const float ChargeResetTolerance = 60;

	/// <summary><c>sv_zombie_reach</c>: the game's attack reach.</summary>
	public const float Reach = 44;

	/// <summary><c>sv_zombie_fix_dawdle</c>: seconds without an enemy before the idle cycle.</summary>
	public const float DawdleAfter = 20;

	/// <summary>Distance at which a shambler commits to a charge. Not exposed as a cvar; tuned.</summary>
	[Property] public float ChargeDistance { get; set; } = 600;

	/// <summary>Chance per second of starting a charge while an enemy is in range. Tuned.</summary>
	[Property] public float ChargeChancePerSecond { get; set; } = 0.35f;

	/// <summary>
	/// A charge is a faster shamble, not a run: shamblers never use <c>ACT_RUN</c> (only runners do), so the
	/// charge pace is the walk clip's own ground speed times this. Tuned, not from the game.
	/// </summary>
	[Property] public float ChargePace { get; set; } = 1.55f;

	/// <summary>How long the brake after a failed charge lasts.</summary>
	[Property] public Vector2 BrakeFor { get; set; } = new( 0.4f, 1 );

	enum State { Walk, Charge, Brake, Dawdle }

	State _state;
	string _idle;
	Vector3 _chargePoint;
	TimeUntil _nextCharge;
	TimeUntil _brakeEnds;
	TimeUntil _nextDawdle;
	TimeSince _sinceCharge;
	(string Name, bool Loop)[] _choices = [];

	/// <summary>
	/// A shambler never runs. NMRiH runs only runner zombies; the shambler's "charge" is a fast shamble
	/// played on the walk clip, so the base creature is held to its walk pace here.
	/// </summary>
	public override bool AllowsRun => false;

	/// <summary>The game's dawdle is interrupted by damage; so is ours.</summary>
	internal override bool AllowsDamageInterrupt( string activity ) => true;

	public override IEnumerable<(string Name, bool Loop)> AnimationChoices => _choices;

	/// <summary>
	/// The brake and the dawdle both own a single ACT_IDLE beat; walking and charging are CreatureNpc's.
	/// SCHED_ZOMBIE_DAWDLE is <c>TASK_STOP_MOVING</c>, <c>TASK_SET_ACTIVITY ACT_IDLE</c>, <c>TASK_WAIT</c>.
	/// </summary>
	public override string Animation => _state is State.Brake or State.Dawdle ? _idle : null;

	protected override void OnConfigure( Model model, ModelSequences sequences )
	{
		_idle = sequences.FindActivity( "ACT_IDLE", "idle" );
		_choices = _idle is null ? System.Array.Empty<(string Name, bool Loop)>() : [(_idle, true)];
		_nextCharge = Game.Random.Float( 1, 3 );
		_nextDawdle = DawdleAfter;
	}

	public override bool Think( GameObject target )
	{
		if ( !Networking.IsHost )
			return false;

		if ( _state == State.Brake )
		{
			Npc.Movement?.Stop();

			if ( !_brakeEnds )
				return true;

			_state = State.Walk;
			_nextCharge = Game.Random.Float( 2, 5 );
		}

		if ( !target.IsValid() )
		{
			if ( _state == State.Charge )
				_state = State.Walk;

			if ( _state == State.Dawdle )
			{
				Npc.Movement?.Stop();

				if ( !_brakeEnds )
					return true;

				_state = State.Walk;
				_nextDawdle = DawdleAfter * 2;
			}
			else if ( _nextDawdle )
			{
				// SCHED_ZOMBIE_DAWDLE: TASK_STOP_MOVING, face around, ACT_IDLE, wait.
				_state = State.Dawdle;
				_brakeEnds = Game.Random.Float( 1.5f, 3 );
				Npc.Movement?.Stop();
				return true;
			}

			return false;
		}

		if ( _state == State.Charge )
		{
			// COND_ZOMBIE_CHARGE_TARGET_MOVED: the target left the point the charge was committed to.
			if ( target.WorldPosition.Distance( _chargePoint ) > ChargeResetTolerance )
			{
				Brake();
				return true;
			}

			// Arrived at the charge point, or the charge has gone on too long: hand back to the normal chase.
			if ( Npc.WorldPosition.Distance( _chargePoint ) <= Reach || _sinceCharge > 3 )
			{
				_state = State.Walk;
				Npc.Movement?.Stop();
				return false;
			}

			// TASK_ZOMBIE_CHARGE_ENEMY: a fast shamble at the committed point, not at where the player is now.
			// No ACT_RUN: the walk clip is played faster (AllowsRun is false for a shambler).
			Npc.Movement?.MoveTo( _chargePoint, Reach, Npc.PaceFor( false ) * ChargePace, null );
			return true;
		}

		var distance = Npc.WorldPosition.Distance( target.WorldPosition );
		if ( _nextCharge && distance > Reach && distance < ChargeDistance && Game.Random.Float() < ChargeChancePerSecond * Time.Delta )
		{
			_state = State.Charge;
			_sinceCharge = 0;
			_chargePoint = target.WorldPosition;
			return true;
		}

		return false;
	}

	void Brake()
	{
		_state = State.Brake;
		_brakeEnds = Game.Random.Float( BrakeFor.x, BrakeFor.y );
		Npc.Movement?.Stop();
	}
}
