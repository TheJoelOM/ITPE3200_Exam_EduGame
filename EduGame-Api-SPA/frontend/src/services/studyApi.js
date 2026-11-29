import api from "./api";

function auth(token) {
  return { headers: { Authorization: `Bearer ${token}` } };
}

export async function loadStudy(resource, token) {
  return (await api.get(`/${resource}`, auth(token))).data;
}

export async function saveStudy(resource, draft, token) {
  const { id, ...data } = draft;
  if (id) await api.put(`/${resource}/${id}`, data, auth(token));
  else await api.post(`/${resource}`, data, auth(token));
}

export async function deleteStudy(resource, id, token) {
  await api.delete(`/${resource}/${id}`, auth(token));
}
