import { ChevronLeft, ChevronRight, MessageSquare } from 'lucide-react';
import { useEffect, useRef, useState } from 'react';
import { Link, useLocation } from 'react-router-dom';
import { ErrorState } from '../../../components/common/states';
import { Button } from '../../../components/ui/button';
import { useSession } from '../../auth/hooks';
import { useCommunity } from '../../communities/hooks';
import type { Post } from '../../posts/types';
import { useComments } from '../hooks';
import { CommentForm } from './comment-form';
import { CommentItem } from './comment-item';

export function CommentSection({ post }: { post: Post }) {
  const section = useRef<HTMLElement>(null);
  const { hash } = useLocation();
  const [page, setPage] = useState(1);
  const session = useSession();
  const user = session.data;
  const community = useCommunity(user ? post.community?.id : undefined);
  const query = useComments(post.id, page);
  const count = query.data?.totalCount ?? post.commentCount;

  useEffect(() => {
    if (hash === '#comments') section.current?.scrollIntoView();
  }, [hash]);

  return (
    <section
      ref={section}
      className="comments-section"
      id="comments"
      aria-labelledby="comments-heading"
    >
      <div className="comments-heading">
        <h2 id="comments-heading">
          <MessageSquare size={20} /> Comments <span>({count})</span>
        </h2>
        <span className="field-hint">Newest first</span>
      </div>
      {session.isPending ? (
        <p role="status">Loading your session…</p>
      ) : session.error ? (
        <ErrorState message={session.error.message} retry={() => void session.refetch()} />
      ) : !user ? (
        <p className="comment-notice">
          <Link to={`/login?returnTo=${encodeURIComponent(`/posts/${post.id}#comments`)}`}>
            Log in
          </Link>{' '}
          to join the conversation.
        </p>
      ) : post.community && community.isPending ? (
        <p role="status">Checking community membership…</p>
      ) : post.community && community.error ? (
        <ErrorState message={community.error.message} retry={() => void community.refetch()} />
      ) : post.community && !community.data?.isMember ? (
        <p className="comment-notice">
          <Link to={`/communities/${post.community.id}`}>Join {post.community.name}</Link> to add a
          comment.
        </p>
      ) : (
        <CommentForm key={user.id} postId={post.id} onSaved={() => setPage(1)} />
      )}
      {query.isPending ? (
        <p className="comment-notice" role="status">
          Loading comments…
        </p>
      ) : query.error ? (
        <ErrorState message={query.error.message} retry={() => void query.refetch()} />
      ) : (
        query.data && (
          <>
            <ol className="comments-list" aria-busy={query.isPlaceholderData}>
              {query.data.items.map((comment) => (
                <CommentItem
                  key={comment.id}
                  comment={comment}
                  userId={user?.id}
                  canReport={!!user && !!post.community}
                  onDeleted={() => {
                    if (query.data.items.length === 1 && page > 1) setPage(page - 1);
                  }}
                />
              ))}
            </ol>
            {query.data.items.length === 0 && (
              <p className="comment-notice" role="status">
                {page === 1
                  ? 'No comments yet. Start the conversation.'
                  : 'No comments on this page.'}
              </p>
            )}
            {query.data.totalPages > 1 && (
              <nav className="pagination" aria-label="Comments pagination">
                <Button
                  variant="outline"
                  size="sm"
                  disabled={page === 1 || query.isPlaceholderData}
                  onClick={() => setPage(page - 1)}
                >
                  <ChevronLeft size={16} /> Previous
                </Button>
                <span>
                  Page {page} of {query.data.totalPages}
                </span>
                <Button
                  variant="outline"
                  size="sm"
                  disabled={page >= query.data.totalPages || query.isPlaceholderData}
                  onClick={() => setPage(page + 1)}
                >
                  Next <ChevronRight size={16} />
                </Button>
              </nav>
            )}
            {query.data.items.length === 0 && page > 1 && (
              <Button variant="outline" size="sm" onClick={() => setPage(1)}>
                Return to first page
              </Button>
            )}
          </>
        )
      )}
    </section>
  );
}
