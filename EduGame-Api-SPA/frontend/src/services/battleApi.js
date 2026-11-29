import api from "./api";

export async function startBattle() {
  const response = await api.post("/battle/start");
  return response.data;
}
export async function submitAnswer(option) {
  const response = await api.post("/battle/answer", { option });
  return response.data;
}

export async function playMove(move) {
  let response = await api.post("/battle/attack", { move });

  if (response.data.enemyTurnPending) {
    response = await api.post("/battle/enemy-turn");
  }

  if (response.data.enemyAttackPending) {
    response = await api.post("/battle/resolve-enemy-attack");
  }

  return response.data;
}

export async function restartBattle() {
  const response = await api.post("/battle/restart");
  return response.data;
}