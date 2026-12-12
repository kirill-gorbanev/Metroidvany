# Геймплейные проверки в PlatformLab (Play): RowI, живой бот «пол» без груза и с грузом, хват таза 10 с. Тег — $1.
cd D:/Metroidvany/MetroidvanyGame
O=../tools/herosim/perf/lab_$1.txt; : > $O
unity command script eval --file ../tools/herosim/platform_lab/lab_rowI.cs --timeout 300 2>&1 | tail -20 >> $O
for f in live_floor0 live_floorL; do
  unity command script eval --file ../tools/herosim/climber/$f.cs 2>&1 | tail -1 > /dev/null
  for i in $(seq 1 40); do r=$(unity command script eval --file ../tools/herosim/climber/live_res.cs 2>&1 | tail -3); [ "$r" != "BUSY" ] && break; sleep 2; done
  echo "$r" >> $O
done
rm -f ../tools/herosim/climber/hold_spin_out.txt
unity command script run --file ../tools/herosim/climber/hold_spin.cs --entry HoldSpin.Start --args '["HIPS","hold",10,0]' 2>&1 | tail -1 >> $O
sleep 16; tail -2 ../tools/herosim/climber/hold_spin_out.txt >> $O
cat $O
