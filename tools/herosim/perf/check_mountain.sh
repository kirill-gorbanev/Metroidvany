# Геймплейная проверка на «Горе 01» (Play): крюк альпиниста (hook_start → 4 с → hook_state)
cd D:/Metroidvany/MetroidvanyGame
unity command script eval --file ../tools/herosim/climber/hook_start.cs 2>&1 | tail -1
sleep 4
unity command script eval --file ../tools/herosim/climber/hook_state.cs 2>&1 | tail -1
