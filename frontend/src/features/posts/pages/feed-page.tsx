import { ArrowUpRight, Feather, Plus, Sparkles } from 'lucide-react';
import { Link, useSearchParams } from 'react-router-dom';
import { Button } from '../../../components/ui/button';
import { Avatar } from '../../../components/ui/avatar';
import { useSession } from '../../auth/hooks';
import { PostList } from '../components/post-list';

export function FeedPage() {
  const { data: user } = useSession();
  const [params, setParams] = useSearchParams();
  const joined = !!user && params.get('feed') === 'joined';

  function selectFeed(showJoined: boolean) {
    const updated = new URLSearchParams(params);
    updated.delete('page');
    if (showJoined) updated.set('feed', 'joined');
    else updated.delete('feed');
    setParams(updated);
  }
  return (
    <>
      <section className="welcome-banner">
        <div className="welcome-copy">
          <span className="eyebrow">
            <span className="live-dot" />A SPACE FOR YOUR PERSPECTIVE
          </span>
          <h1>
            Good ideas deserve
            <br />a place to <span>belong.</span>
          </h1>
          <p>
            Big thoughts. Small discoveries. A little bit of you.
            <br className="desktop-break" /> Share what’s on your mind, and find a fresh
            perspective.
          </p>
          <Button asChild size="sm">
            <Link to="/posts/new">
              Make yourself heard
              <ArrowUpRight size={16} />
            </Link>
          </Button>
        </div>
        <div className="thread-art" aria-hidden="true">
          <div className="art-grid" />
          <div className="art-orbit orbit-one" />
          <div className="art-orbit orbit-two" />
          <div className="art-paper paper-back">
            <span />
            <span />
            <span />
          </div>
          <div className="art-paper paper-front">
            <Feather size={28} strokeWidth={1.5} />
            <span />
            <span />
            <span />
            <div className="art-mini-lines">
              <i />
              <i />
              <i />
            </div>
          </div>
          <span className="art-spark">
            <Sparkles size={23} strokeWidth={1.5} />
          </span>
          <span className="art-dot" />
        </div>
      </section>
      <Link to="/posts/new" className="composer">
        <Avatar username={user?.username ?? 'your_perspective'} />
        <span>{user ? `What’s on your mind, ${user.username}?` : 'A thought worth sharing?'}</span>
        <span className="composer-action">
          <Plus size={17} />
          <span>Create a post</span>
        </span>
      </Link>
      <div className="feed-heading">
        <div>
          <span className="section-kicker">THE FEED</span>
          <h2>
            A fresh perspective<span>.</span>
          </h2>
        </div>
        <span className="sort-label">
          <span className="live-dot" />
          Newest first
        </span>
      </div>
      {user && (
        <div className="mb-4 flex flex-wrap gap-2" role="group" aria-label="Feed filter">
          <Button
            size="sm"
            variant={joined ? 'outline' : 'default'}
            aria-pressed={!joined}
            onClick={() => selectFeed(false)}
          >
            All posts
          </Button>
          <Button
            size="sm"
            variant={joined ? 'default' : 'outline'}
            aria-pressed={joined}
            onClick={() => selectFeed(true)}
          >
            My communities
          </Button>
        </div>
      )}
      <PostList
        key={joined ? user?.id : 'all'}
        joinedUserId={joined ? user?.id : undefined}
      />
    </>
  );
}
