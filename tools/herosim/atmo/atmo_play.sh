# Play (если не идёт) + ждать героя; аргументы — строки measure_args.txt, по одной на замер (в кавычках)
st=$(unity command editor status 2>&1 | grep playMode)
case "$st" in *stopped*) unity command editor.playmode start >/dev/null 2>&1;; esac
for i in $(seq 1 30); do r=$(unity command script eval 'var h=Fortress.Hero.Arm2.Arm2Hero.Live; return UnityEditor.EditorApplication.isPlaying + " " + (h!=null && h.body!=null && h.body.Rb!=null);' 2>&1 | tail -1); [ "$r" = "True True" ] && break; sleep 3; done
echo "play: $r"
for t in "$@"; do echo "$t" > ../tools/herosim/atmo/measure_args.txt; unity command script eval --file ../tools/herosim/atmo/measure.cs --timeout 300 2>&1 | tail -2; done
