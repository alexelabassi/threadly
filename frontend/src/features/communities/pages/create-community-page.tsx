import { zodResolver } from '@hookform/resolvers/zod';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { ArrowLeft } from 'lucide-react';
import { useForm } from 'react-hook-form';
import { Link, useNavigate } from 'react-router-dom';
import { z } from 'zod';
import { ApiError } from '../../../api/client';
import { Button } from '../../../components/ui/button';
import { sessionKey } from '../../auth/hooks';
import { communitiesApi, type CommunityValues } from '../api';
import { communityListKey } from '../hooks';

const schema = z.object({
  name: z
    .string()
    .trim()
    .min(3, 'Use at least 3 characters.')
    .max(50, 'Use 50 characters or fewer.')
    .regex(
      /^[A-Za-z0-9][A-Za-z0-9 _-]*$/,
      'Start with a letter or number and use only letters, numbers, spaces, hyphens, or underscores.',
    ),
  description: z
    .string()
    .trim()
    .min(1, 'Enter a short description.')
    .max(300, 'Keep the description to 300 characters or fewer.'),
});

export function CreateCommunityPage() {
  const client = useQueryClient();
  const navigate = useNavigate();
  const form = useForm<CommunityValues>({
    resolver: zodResolver(schema),
    defaultValues: { name: '', description: '' },
  });
  const creation = useMutation({
    mutationFn: communitiesApi.create,
    onSuccess: (community) => {
      void client.invalidateQueries({ queryKey: communityListKey });
      navigate(`/communities/${community.id}`);
    },
    onError: (error) => {
      if (error instanceof ApiError && error.status === 401)
        void client.invalidateQueries({ queryKey: sessionKey });
    },
  });
  const nameError = form.formState.errors.name?.message;
  const descriptionError = form.formState.errors.description?.message;
  const serverErrors =
    creation.error instanceof ApiError ? Object.values(creation.error.errors ?? {}).flat() : [];

  return (
    <>
      <Link className="back-link" to="/communities">
        <ArrowLeft size={16} /> Back to communities
      </Link>
      <header className="page-heading">
        <h1>Create a community</h1>
      </header>
      <form
        className="editor-card"
        noValidate
        onSubmit={form.handleSubmit((values) => creation.mutate(values))}
      >
        <div className="editor-fields">
          <div className="field">
            <label htmlFor="community-name">Name</label>
            <input
              id="community-name"
              required
              aria-invalid={!!nameError}
              aria-describedby="community-name-hint community-name-error"
              {...form.register('name')}
            />
            <span id="community-name-hint" className="field-hint">
              3–50 characters. Start with a letter or number. Spaces, hyphens, and underscores are
              allowed.
            </span>
            <span className="field-error" id="community-name-error" role="alert">
              {nameError}
            </span>
          </div>
          <div className="field">
            <label htmlFor="community-description">Description</label>
            <textarea
              id="community-description"
              rows={4}
              className="!min-h-24"
              required
              aria-invalid={!!descriptionError}
              aria-describedby="community-description-error"
              {...form.register('description')}
            />
            <span className="field-error" id="community-description-error" role="alert">
              {descriptionError}
            </span>
          </div>
          {creation.error && (
            <p className="form-error" role="alert">
              {serverErrors.length ? serverErrors.join(' ') : creation.error.message}
            </p>
          )}
        </div>
        <div className="editor-bottom">
          <Button variant="ghost" asChild>
            <Link to="/communities">Cancel</Link>
          </Button>
          <Button type="submit" disabled={creation.isPending}>
            Create community
          </Button>
        </div>
      </form>
    </>
  );
}
