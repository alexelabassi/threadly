import { zodResolver } from '@hookform/resolvers/zod';
import { Loader2 } from 'lucide-react';
import { useId } from 'react';
import { useForm } from 'react-hook-form';
import { z } from 'zod';
import { Button } from '../../../components/ui/button';
import { commentsApi } from '../api';
import { useCommentMutation } from '../hooks';
import type { Comment, CommentValues } from '../types';

const schema = z.object({
  content: z
    .string()
    .trim()
    .min(1, 'Write a comment first.')
    .max(5000, 'Use 5,000 characters or fewer.'),
});

export function CommentForm({
  postId,
  comment,
  onSaved,
  onCancel,
}: {
  postId: string;
  comment?: Comment;
  onSaved: () => void;
  onCancel?: () => void;
}) {
  const id = useId();
  const form = useForm<CommentValues>({
    resolver: zodResolver(schema),
    defaultValues: { content: comment?.content ?? '' },
  });
  const mutation = useCommentMutation(postId, (values: CommentValues) =>
    comment ? commentsApi.update(postId, comment.id, values) : commentsApi.create(postId, values),
  );

  return (
    <form
      className="comment-form"
      noValidate
      onSubmit={form.handleSubmit((values) =>
        mutation.mutate(values, {
          onSuccess: () => {
            form.reset({ content: '' });
            onSaved();
          },
        }),
      )}
    >
      <div className="field">
        <label htmlFor={id}>{comment ? 'Edit your comment' : 'Add a comment'}</label>
        <textarea
          id={id}
          rows={3}
          maxLength={5000}
          placeholder="Join the conversation…"
          disabled={mutation.isPending}
          aria-invalid={!!form.formState.errors.content}
          aria-describedby={`${id}-error ${id}-hint`}
          {...form.register('content')}
        />
        <span id={`${id}-hint`} className="field-hint">
          Up to 5,000 characters.
        </span>
        <span id={`${id}-error`} className="field-error" role="alert">
          {form.formState.errors.content?.message}
        </span>
      </div>
      {mutation.error && (
        <p className="form-error" role="alert">
          {mutation.error.message}
        </p>
      )}
      <div className="comment-actions">
        {onCancel && (
          <Button
            type="button"
            variant="ghost"
            size="sm"
            disabled={mutation.isPending}
            onClick={onCancel}
          >
            Cancel
          </Button>
        )}
        <Button type="submit" size="sm" disabled={mutation.isPending}>
          {mutation.isPending && <Loader2 size={15} className="spin" />}
          {comment ? 'Save comment' : 'Post comment'}
        </Button>
      </div>
    </form>
  );
}
