import * as AlertDialog from '@radix-ui/react-alert-dialog';
import { formatDistanceToNowStrict } from 'date-fns';
import { Loader2, PenLine, Trash2 } from 'lucide-react';
import { useState } from 'react';
import { Link } from 'react-router-dom';
import { Avatar } from '../../../components/ui/avatar';
import { Button } from '../../../components/ui/button';
import { ReportComment } from '../../moderation/components/report-comment';
import { commentsApi } from '../api';
import { useCommentMutation } from '../hooks';
import type { Comment } from '../types';
import { CommentForm } from './comment-form';

export function CommentItem({
  comment,
  userId,
  canReport,
  onDeleted,
}: {
  comment: Comment;
  userId?: string;
  canReport: boolean;
  onDeleted: () => void;
}) {
  const [editing, setEditing] = useState(false);
  const [confirming, setConfirming] = useState(false);
  const deletion = useCommentMutation(
    comment.postId,
    () => commentsApi.delete(comment.postId, comment.id),
    () => {
      setConfirming(false);
      onDeleted();
    },
  );
  const isAuthor = userId === comment.author.id;

  return (
    <li className="comment-item">
      <article aria-label={`Comment by ${comment.author.username}`}>
        <div className="post-meta">
          <Link to={`/u/${comment.author.username}`} className="author-link">
            <Avatar username={comment.author.username} />
            <span>{comment.author.username}</span>
          </Link>
          <span className="meta-dot">·</span>
          <time dateTime={comment.createdAt} title={new Date(comment.createdAt).toLocaleString()}>
            {formatDistanceToNowStrict(new Date(comment.createdAt), { addSuffix: true })}
          </time>
          {comment.updatedAt && (
            <span title={new Date(comment.updatedAt).toLocaleString()}>· Edited</span>
          )}
        </div>
        {editing && isAuthor ? (
          <CommentForm
            postId={comment.postId}
            comment={comment}
            onSaved={() => setEditing(false)}
            onCancel={() => setEditing(false)}
          />
        ) : (
          <p className="comment-body">{comment.content}</p>
        )}
        {isAuthor && !editing && (
          <div className="comment-actions">
            <Button variant="ghost" size="sm" onClick={() => setEditing(true)}>
              <PenLine size={14} /> Edit
            </Button>
            <AlertDialog.Root open={confirming} onOpenChange={setConfirming}>
              <AlertDialog.Trigger asChild>
                <Button variant="ghost" size="sm" className="delete-trigger">
                  <Trash2 size={14} /> Delete
                </Button>
              </AlertDialog.Trigger>
              <AlertDialog.Portal>
                <AlertDialog.Overlay className="dialog-overlay" />
                <AlertDialog.Content className="dialog-content">
                  <AlertDialog.Title>Delete this comment?</AlertDialog.Title>
                  <AlertDialog.Description>
                    This permanently deletes your comment.
                  </AlertDialog.Description>
                  {deletion.error && (
                    <p className="form-error" role="alert">
                      {deletion.error.message}
                    </p>
                  )}
                  <div className="dialog-actions">
                    <AlertDialog.Cancel asChild>
                      <Button variant="outline" disabled={deletion.isPending}>
                        Keep comment
                      </Button>
                    </AlertDialog.Cancel>
                    <Button
                      variant="destructive"
                      disabled={deletion.isPending}
                      onClick={() => deletion.mutate(undefined)}
                    >
                      {deletion.isPending && <Loader2 size={15} className="spin" />}Delete comment
                    </Button>
                  </div>
                </AlertDialog.Content>
              </AlertDialog.Portal>
            </AlertDialog.Root>
          </div>
        )}
        {canReport && !isAuthor && !editing && (
          <div className="comment-actions">
            <ReportComment postId={comment.postId} commentId={comment.id} />
          </div>
        )}
      </article>
    </li>
  );
}
