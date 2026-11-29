import api from "./api";
function battlePost(path, data, token) {
  const config = token
    ? { headers: { Authorization: `Bearer ${token}` } }
    : {};

  return api.post(path, data, config);
}

export async function startBattle(token, adventureId) {
  const query = adventureId == null ? "" : `?adventureId=${encodeURIComponent(adventureId)}`;
  const response = await battlePost(`/battle/start${query}`, undefined, token);
  return response.data;
}
export async function submitAnswer(option, token) {
  const response = await battlePost("/battle/answer", { option }, token)
  return response.data;
}

export async function playMove(move, token) {
  let response = await battlePost("/battle/attack", { move }, token);

  if (response.data.enemyTurnPending) {
    response = await battlePost("/battle/enemy-turn", undefined, token);
  }

  if (response.data.enemyAttackPending) {
    response = await battlePost("/battle/resolve-enemy-attack", undefined, token);
  }

  return response.data;
}

export async function restartBattle(token, adventureId) {
  const query = adventureId == null ? "" : `?adventureId=${encodeURIComponent(adventureId)}`;
  const response = await battlePost(`/battle/restart${query}`, undefined, token);
  return response.data;
}
