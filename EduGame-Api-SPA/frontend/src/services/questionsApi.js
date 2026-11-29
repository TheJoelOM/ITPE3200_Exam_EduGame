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

export async function getQuestions() {
  const response = await api.get("/questions");
  return response.data;
}

export async function createQuestion(question, token) {
  const response = await api.post("/questions", question, {
    headers: { Authorization: `Bearer ${token}` },
  });
  return response.data;
}