// Client-side API service for the battle endpoints.

import api from "./api";

function adventureQuery(adventureId) {
  return adventureId == null ? "" : `?adventureId=${encodeURIComponent(adventureId)}`;
}

export async function startBattle(adventureId) {
  const response = await api.post(`/battle/start${adventureQuery(adventureId)}`);
  return response.data;
}

export async function submitAnswer(option) {
  const response = await api.post("/battle/answer", { option });
  return response.data;
}

// One move = the player's attack, then the monster's turn, then the monster's attack.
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

export async function restartBattle(adventureId) {
  const response = await api.post(`/battle/restart${adventureQuery(adventureId)}`);
  return response.data;
}
