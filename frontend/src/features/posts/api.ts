import { api } from '../../api/client';
import type { PageResult, Post, PostValues } from './types';

export const postsApi = {
  list: (page: number, username?: string, communityId?: string, joinedUserId?: string) => {
    const path = communityId
      ? `/communities/${encodeURIComponent(communityId)}/posts`
      : username
        ? `/users/${encodeURIComponent(username)}/posts`
        : joinedUserId
          ? '/posts/joined'
          : '/posts';
    return api<PageResult<Post>>(`${path}?page=${page}&pageSize=5`);
  },
  get: (id: string) => api<Post>(`/posts/${id}`),
  create: (values: PostValues, communityId?: string) =>
    api<Post>(communityId ? `/communities/${encodeURIComponent(communityId)}/posts` : '/posts', {
      method: 'POST',
      body: JSON.stringify(values),
    }),
  update: (id: string, values: PostValues) =>
    api<Post>(`/posts/${id}`, { method: 'PUT', body: JSON.stringify(values) }),
  delete: (id: string) => api<void>(`/posts/${id}`, { method: 'DELETE' }),
};
