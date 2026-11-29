import api from "./api";

export async function startBattle() {
  const response = await api.post("/battle/start");
  return response.data;
}