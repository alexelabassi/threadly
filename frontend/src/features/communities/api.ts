import { api } from '../../api/client';
import type { Author } from '../posts/types';

export interface Community {
  id: string;
  name: string;
  description: string;
  owner: Author;
  memberCount: number;
  isMember: boolean;
  canModerate: boolean;
}

export interface CommunityValues {
  name: string;
  description: string;
}

export const communitiesApi = {
  list: (search: string) => api<Community[]>(`/communities?q=${encodeURIComponent(search)}`),
  get: (id: string) => api<Community>(`/communities/${encodeURIComponent(id)}`),
  create: (values: CommunityValues) =>
    api<Community>('/communities', { method: 'POST', body: JSON.stringify(values) }),
  membership: (id: string, join: boolean) =>
    api<Community>(`/communities/${encodeURIComponent(id)}/membership`, {
      method: join ? 'POST' : 'DELETE',
    }),
};
