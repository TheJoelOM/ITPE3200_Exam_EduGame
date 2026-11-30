// Client-side API service for login/register and questions.
// The pages call these functions instead of using axios directly.

import api from "./api";

export async function register(email, password) {
  await api.post("/auth/register", { email, password });
}

// Returns the access token from the API.
export async function login(email, password) {
  const response = await api.post("/auth/login?useCookies=false", { email, password });
  return response.data.accessToken;
}

export async function getQuestions(filters) {
  const response = await api.get("/questions", { params: filters });
  return response.data;
}

export async function getQuestion(id) {
  const response = await api.get(`/questions/${id}`);
  return response.data;
}

export async function createQuestion(question) {
  const response = await api.post("/questions", question);
  return response.data;
}

export async function updateQuestion(id, question) {
  await api.put(`/questions/${id}`, question);
}

export async function deleteQuestion(id) {
  await api.delete(`/questions/${id}`);
}
