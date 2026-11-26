import { zodResolver } from '@hookform/resolvers/zod';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useForm } from 'react-hook-form';
import { Link } from 'react-router-dom';
import { z } from 'zod';
import { ErrorState } from '../../../components/common/states';
import { Button } from '../../../components/ui/button';
import { moderationApi } from '../api';

const schema = z.object({
  username: z
    .string()
    .trim()
    .regex(/^[A-Za-z0-9_]{3,24}$/, 'Enter a valid Threadly username.'),
});

export function ManageModerators({
  communityId,
  viewerId,
}: {
  communityId: string;
  viewerId: string;
}) {
  const client = useQueryClient();
  const queryKey = ['moderation', 'moderators', communityId, viewerId] as const;
  const moderators = useQuery({
    queryKey,
    queryFn: () => moderationApi.moderators(communityId),
    staleTime: 0,
    gcTime: 0,
    retry: false,
  });
  const form = useForm<z.infer<typeof schema>>({
    resolver: zodResolver(schema),
    defaultValues: { username: '' },
  });
  const changeRole = useMutation({
    mutationFn: ({ username, enabled }: { username: string; enabled: boolean }) =>
      moderationApi.setModerator(communityId, username, enabled),
    onSuccess: (_, { enabled }) => {
      if (enabled) form.reset();
      return client.invalidateQueries({ queryKey });
    },
  });
  const usernameError = form.formState.errors.username?.message;

  return (
    <section className="post-card mt-6">
      <h2 className="text-lg font-semibold">Manage moderators</h2>
      <p className="mt-2 text-sm text-[var(--muted)]">Add a community member by username.</p>
      <form
        className="field mt-4"
        noValidate
        onSubmit={form.handleSubmit(({ username }) =>
          changeRole.mutate({ username, enabled: true }),
        )}
      >
        <label htmlFor="moderator-username">Username</label>
        <div className="flex flex-wrap items-center gap-2">
          <input
            className="min-w-0 flex-1"
            id="moderator-username"
            required
            aria-invalid={!!usernameError}
            aria-describedby="moderator-username-error"
            {...form.register('username')}
          />
          <Button type="submit" disabled={changeRole.isPending}>
            Add moderator
          </Button>
        </div>
        <span className="field-error" id="moderator-username-error" role="alert">
          {usernameError}
        </span>
      </form>
      {changeRole.error && (
        <p className="form-error mb-4" role="alert">
          {changeRole.error.message}
        </p>
      )}
      {moderators.isPending ? (
        <p role="status" className="text-sm">
          Loading moderators…
        </p>
      ) : moderators.error ? (
        <ErrorState message={moderators.error.message} retry={() => void moderators.refetch()} />
      ) : moderators.data.length === 0 ? (
        <p className="text-sm text-[var(--muted)]">No appointed moderators yet.</p>
      ) : (
        <ul aria-label="Appointed moderators" className="divide-y divide-[var(--border)]">
          {moderators.data.map(({ id, username }) => (
            <li key={id} className="flex flex-wrap items-center justify-between gap-2 py-2">
              <Link to={`/u/${username}`} className="text-sm font-semibold underline">
                {username}
              </Link>
              <Button
                variant="outline"
                size="sm"
                aria-label={`Revoke moderator access for ${username}`}
                disabled={changeRole.isPending}
                onClick={() => changeRole.mutate({ username, enabled: false })}
              >
                Revoke access
              </Button>
            </li>
          ))}
        </ul>
      )}
    </section>
  );
}
