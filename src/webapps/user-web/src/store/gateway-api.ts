import { createApi, fetchBaseQuery } from '@reduxjs/toolkit/query/react';

export const gatewayApi = createApi({
  reducerPath: 'gatewayApi',
  baseQuery: fetchBaseQuery({
    baseUrl: '/api/v1',
  }),
  tagTypes: [
    'Posts',
    'Post',
    'Categories',
    'Tags',
    'Author',
    'Comments',
    'Bookmarks',
    'Notifications',
    'Settings',
  ],
  endpoints: () => ({}),
});
