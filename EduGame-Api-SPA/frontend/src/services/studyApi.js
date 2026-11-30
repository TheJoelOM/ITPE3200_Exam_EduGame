import api from "./api";

// resource is either "subjects" or "adventures".
export async function loadStudy(resource) {
  const response = await api.get(`/${resource}`);
  return response.data;
}

export async function saveStudy(resource, draft) {
  const { id, ...data } = draft;
  if (id) {
    await api.put(`/${resource}/${id}`, data);
  } else {
    await api.post(`/${resource}`, data);
  }
}

export async function deleteStudy(resource, id) {
  await api.delete(`/${resource}/${id}`);
}
