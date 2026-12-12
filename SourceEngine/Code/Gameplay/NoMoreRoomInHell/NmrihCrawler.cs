namespace Source1.NoMoreRoomInHell;

/// <summary>
/// A crawler: the same infected model on its belly. NMRiH switches a zombie to its crawl activities when it
/// becomes a crawler, and only the shared model carries them — <c>ACT_CRAWL</c> and <c>ACT_CRAWL_IDLE</c>
/// (sequence names <c>crawl</c> / <c>crawlidle</c>) are both present in <c>models/nmr_zombie/nmr_shared.mdl</c>.
/// <para>
/// Overriding the locomotion clips is what makes the port crawl at all: the base creature resolves
/// <c>ACT_WALK</c> / <c>ACT_IDLE</c> by activity, so its sequence-name fallbacks would keep a crawler upright.
/// The run slot is the crawl clip as well, which is what stops a crawler from ever choosing <c>ACT_RUN</c>.
/// </para>
/// </summary>
public sealed class NmrihCrawler : CreatureNpc
{
	private protected override (string Idle, string Walk, string Run) LocomotionClips( ModelSequences sequences )
	{
		var idle = sequences.FindActivity( "ACT_CRAWL_IDLE", "crawlidle" ) ?? sequences.FindActivity( "ACT_IDLE", "idle" );
		var crawl = sequences.FindActivity( "ACT_CRAWL", "crawl" ) ?? sequences.FindActivity( "ACT_WALK", "walk" );
		return (idle, crawl, crawl);
	}
}
