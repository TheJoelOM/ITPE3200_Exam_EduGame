import api from "./api";

export async function register(email, password) {
  await api.post("/auth/register", { email, password });
}

export async function login(email, password) {
  const response = await api.post("/auth/login?useCookies=false", {
    email,
    password,
  });
  return response.data.accessToken;
}

function auth(token) {
  return token ? { Authorization: `Bearer ${token}` } : {};
}

export async function getQuestions(token, params) {
  const response = await api.get("/questions", { headers: auth(token), params });
  return response.data;
}

export async function createQuestion(question, token) {
  const response = await api.post("/questions", question, { headers: auth(token) });
  return response.data;
}

export async function getQuestion(id, token) {
  const response = await api.get(`/questions/${id}`, { headers: auth(token) });
  return response.data;
}

export async function updateQuestion(id, question, token) {
  await api.put(`/questions/${id}`, question, { headers: auth(token) });
}

export async function deleteQuestion(id, token) {
  await api.delete(`/questions/${id}`, { headers: auth(token) });
}