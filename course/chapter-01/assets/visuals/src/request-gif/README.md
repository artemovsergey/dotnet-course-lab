# Анимация пути HTTP-запроса

Шесть кадров 1600×900. Кадр подсвечивает один шаг: клиент, маршрут, endpoint,
EF Core, SQLite, JSON.

Сборка GIF:

```bash
for f in frame-*.svg; do
  rsvg-convert -w 1200 -h 675 "$f" -o "${f%.svg}.png"
done
ffmpeg -y -framerate 1 -loop 0 -i 'frame-%02d.png' \
  -vf 'scale=1000:-1:flags=lanczos,split[s0][s1];[s0]palettegen[p];[s1][p]paletteuse' \
  -loop 0 ../../ch01-request.gif
```
