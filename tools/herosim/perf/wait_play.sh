# Play (если остановлен) и ждать героя. Не трогает чужой Play: если уже идёт — просто ждёт героя.
st=$(unity command editor status 2>&1 | grep playMode)
case "$st" in *stopped*) unity command editor.playmode start >/dev/null 2>&1;; esac
for i in $(seq 1 40); do r=$(unity command script eval 'var h=Fortress.Hero.Arm2.Arm2Hero.Live; return UnityEditor.EditorApplication.isPlaying + " " + (h!=null && h.body!=null && h.body.Rb!=null);' 2>&1 | tail -1); [ "$r" = "True True" ] && break; sleep 3; done
echo "play: $r"
