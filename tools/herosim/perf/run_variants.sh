# по строке на прогон: «тег W H варианты»; points
cd D:/Metroidvany/MetroidvanyGame
for line in "$@"; do echo "${line%% *} points ${line#* }" > ../tools/herosim/perf/perf_args.txt; unity command script eval --file ../tools/herosim/perf/perf.cs --timeout 300 2>&1 | grep -v "warning\|^  at" | tail -1 | python -c "
import sys,re
s=sys.stdin.read()
head=s.split(' | ')[0]; print(head)
for part in s.split(' | ')[1:]:
    m=lambda k: (re.search(r'\b'+k+r' ([\d.\-]+)',part) or [None,'?'])[1]
    print('   ',part.split(':')[0],'HDgpu',m('gpu'),'HDcpu',m('HD cpu'),'frameCpu',m('frame cpu'),'rnd',m('rnd'),'tris',m('tris'),'dc',m('drawCalls'),'shCast',m('shCast'),'setpass',m('setpass'),'gc',m('gcB'))
"; done
