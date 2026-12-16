---
name: feedback-commit-each-step
description: "Arm2 hero controller work — commit after each finished, measured fix without waiting to be asked"
metadata:
  node_type: memory
  type: feedback
  originSessionId: 4798a3bf-7a72-4b0b-9c41-1827c0d82fe2
  modified: 2026-11-29T10:38:09.493Z
---

Автор 2026-11-29 (сессия контроллера героя Arm2, после нескольких незакоммиченных правок подряд): «коммиты не забывай!»

**Why:** раньше в этой задаче действовало «коммит только по просьбе автора» (из промта задачи); правки копились незакоммиченными по нескольку ходов.

**How to apply:** после каждой законченной и замеренной правки контроллера — коммит сразу (моя интерпретация: без отдельной просьбы; push — по-прежнему только по просьбе). В коммит не брать `MetroidvanyGame/ProjectSettings/ProjectSettings.asset`, `MetroidvanyGame/.idea/`, чужие изменённые файлы (HeroArmCourse.unity и его атмосфера, промты платформера) и записи автора `tools/herosim/rec/`.
