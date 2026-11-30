import axios from "axios";

// The API address can be changed in a .env file (VITE_API_URL). Otherwise the local API is used.
const api = axios.create({
  baseURL: import.meta.env.VITE_API_URL ?? "http://localhost:5029/api",
  withCredentials: true,
});

// Add the saved login token to every request, so the pages don't have to.
api.interceptors.request.use(config => {
  const token = localStorage.getItem("token");
  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }
  return config;
});

// If the token has expired, the API answers 401. Remove the old token and reload as signed out.
api.interceptors.response.use(
  response => response,
  error => {
    if (error.response?.status === 401 && localStorage.getItem("token")) {
      localStorage.removeItem("token");
      window.location.reload();
    }
    return Promise.reject(error);
  }
);

export default api;
