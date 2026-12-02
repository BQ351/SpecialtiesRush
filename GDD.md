# Specialties Rush — Documento de Diseño de Juego (GDD)

> Versión 0.4 · Noviembre 2026 · Estado: semana 1 completada, semana 2 (contenido) en curso — ver §13 Registro de avance

---

## 1. Ficha técnica

| Elemento | Definición |
|---|---|
| Título | Specialties Rush |
| Género | Crafting + Puzzle Quest en primera persona |
| Plataforma | PC (Windows) |
| Motor | Unity 6 con Universal Render Pipeline (URP) |
| Estilo visual | Low poly, colores saturados y cálidos |
| Modo de la beta | Un jugador |
| Público objetivo | 10–16 años (edad de Conquistadores) y líderes del club; apto para todo público |
| Equipo | 1 persona + IA |
| Duración hasta la beta | 3 semanas |
| Duración de la beta | Un campamento de 3 días: 5 min reales por día despierto (≈15 min + transiciones). Antes: 45–60 min (ver §4.5 y riesgos) |
| Assets | Unity Asset Store (packs low poly) |

---

## 2. Concepto

**En una frase:** Eres un conquistador en un campamento: recolectas materiales, los guardas con cabeza, fabricas lo que necesitas y resuelves retos prácticos contrarreloj para ganar insignias de especialidad.

**Marco del juego:** el jugador llega a un campamento de **3 días** y debe completar todas las especialidades que se le piden para **investirse de clase**. Cada noche se reporta en la fogata y duerme en su carpa; al terminar el tercer día, el campamento se acaba (ver §4.5).

**Fantasía del jugador:** "Sé hacer cosas de verdad". Al terminar una especialidad, el jugador ha practicado (de forma simplificada) una habilidad real: atar un nudo, encender una fogata segura, identificar un árbol.

**Inspiración:** el programa de Especialidades del Club de Conquistadores (Iglesia Adventista del Séptimo Día). Según la División Sudamericana, las especialidades son *cursos rápidos de carácter explorador* con requisitos prácticos y teóricos, que introducen al joven en un tema. El juego traslada esa idea: **cada especialidad es una mini-aventura corta con requisitos prácticos (puzles físicos / crafteo) y teóricos (puzles de conocimiento).**

> Aviso: Specialties Rush es un proyecto independiente inspirado en el programa. Los requisitos del juego son adaptaciones jugables y no sustituyen el *Manual de Especialidades* oficial.

---

## 3. Pilares de diseño

1. **Aprender haciendo.** Cada puzle imita los pasos reales de la habilidad. Si no se parece a la actividad real, no entra.
2. **Recolectar → guardar → craftear → demostrar.** Todo requisito práctico pasa por ese ciclo; nada aparece "gratis".
3. **Presión amable.** El cronómetro premia la maestría (oro/plata/bronce), pero nunca hace perder la insignia: siempre se puede terminar.
4. **Respeto por el programa.** Tono positivo, compañerismo, cuidado de la naturaleza y valores del club, sin sermones.

---

## 4. Bucle de juego

### 4.1 Bucle corto (1–3 min)
```
Explorar el campamento → Recolectar recursos → Organizar la mochila
        ↑                                              ↓
  Ganar estrellas  ←  Resolver el requisito  ←  Craftear en la estación
```

### 4.2 Bucle medio (10–15 min) — una especialidad
1. El jugador acepta una especialidad en el **Tablero del Campamento**.
2. Aparece la lista de **requisitos** (3–5) en el HUD.
3. Cada requisito inicia su propio cronómetro al comenzar.
4. Al completar todos los requisitos → **ceremonia de investidura**: la insignia se cose en la banda con el rango obtenido.

### 4.3 Bucle largo — progresión
- Completar especialidades da **Puntos de Campamento** que suben la **clase** del jugador: Amigo → Compañero → Explorador → Orientador → Viajero → Guía. (La beta llega hasta Compañero.)
- Cada clase desbloquea **estaciones** (categorías) nuevas del campamento.
- Completar 3 especialidades de una misma categoría otorga su **Maestría** (meta a largo plazo; en la beta, solo se muestra el progreso).

### 4.4 El "Rush"
- Cada requisito tiene un tiempo objetivo con tres umbrales: **Oro / Plata / Bronce**.
- El tiempo empieza al interactuar con el requisito, no al aceptar la especialidad (así la exploración no castiga).
- Rango de la insignia = promedio de los rangos de sus requisitos.
- Se puede **repetir** una especialidad para mejorar el rango (modo "Reto").

### 4.5 El campamento de 3 días (decidido en v0.4)
- **Objetivo:** completar en 3 días todas las especialidades que se piden para investirse de clase (en la beta: clase Amigo).
- **Reloj:** cada día va de las **05:00 a las 24:00** y dura **5 minutos reales** (≈ 3,8 horas de juego por minuto). La noche (00:00–05:00) no se juega: se salta al dormir. El HUD muestra arriba "Día N/3 · HH:MM".
- **Reportarse:** desde las **21:00** el jugador puede ir al **libro de guardia de la fogata** y reportarse para dormir; el HUD avisa a las 21:00 y a las 23:00 ("¡Última hora!").
- **Medianoche sin reportarse:** un líder lo acompaña a su carpa (fundido a negro) y queda anotado como **"llegó tarde"**; no hay castigo duro, pero cuenta en el resumen final (y podrá restar algo de puntuación).
- **Mañana:** a las **05:00** el jugador despierta a la entrada de **su carpa** (la del banderín amarillo) y sigue con las especialidades que le falten.
- **Fin:** al dormir la noche del día 3 el campamento se acaba: pantalla final con el resumen (noches tarde; especialidades e investidura cuando exista el `SpecialtyManager`) y botón "Volver a empezar".
- **Ambiente:** iluminación día/noche (amanecer y atardecer dorados, noche azulada pero jugable); de noche se encienden la fogata y el farol de las carpas.
- **Atajos de prueba** (solo editor / build de desarrollo): F7 adelanta 1 hora, F8 salta a las 20:55.

---

## 5. Mecánicas

### 5.1 Movimiento e interacción
- Primera persona: caminar, correr (con stamina suave), saltar, agacharse.
- Interacción con raycast desde el centro de la pantalla; el objeto interactuable se resalta con contorno y aparece el texto "[E] Recolectar / Usar".
- Sin daño ni muerte en la beta. Los "fallos" en puzles solo reinician el paso.

### 5.2 Recolección
- **Nodos de recurso** repartidos por el mapa; cada uno da 1–3 unidades y reaparece tras 90 s.
- Algunos requieren herramienta (p. ej. leña gruesa → hacha de mano).
- Mensaje de cuidado ambiental: los árboles vivos no se talan; la madera se recoge del suelo (ramas caídas). Coherente con la especialidad de Árboles.

| Recurso | Dónde | Herramienta |
|---|---|---|
| Ramas secas | Suelo del bosque | — |
| Leña gruesa | Troncos caídos | Hacha de mano |
| Yesca (hierba seca, corteza) | Pradera, abedules | — |
| Piedras | Orilla del río, estanque y poza | — |
| Piedras (rocas grandes) | Orilla del río y valle junto a la cascada (2 por golpe) | Pico |
| Fibra vegetal | Arbustos | — |
| Cuerda | Almacén del campamento / crafteo | — |
| Agua | Río / bomba | Cantimplora |
| Hojas y muestras | Árboles específicos | Bolsa de muestras |

**Herramientas y equipo del campamento** (objetos únicos, se toman con [E]; las herramientas van al acceso rápido):

| Objeto | Dónde está | Uso |
|---|---|---|
| Hacha de mano | Clavada en un tocón de leñador (borde del bosque, colina izquierda) | Partir leña de troncos caídos |
| Pico | Clavado en una roca junto a la poza de la cascada | Picar rocas grandes |
| Pala | Clavada en un montículo del área de agricultura (terraza) | Cavar (pendiente de uso) |
| Azada | Clavada en un surco del área de agricultura | Preparar la tierra (pendiente de uso) |
| Mapa, brújula, cantimplora | Mesa de la cabaña principal | Orientación / agua |
| Linterna, caja de cerillos | Mesa de la cabaña de líderes A | Luz / encender la fogata |
| Botiquín, binoculares | Mesa de la cabaña de líderes B | Primeros auxilios / observación |

### 5.3 Gestión de almacenamiento
- **Mochila en cuadrícula** de 6×4 casillas. Cada objeto ocupa una forma (1×1, 1×2, 2×2…) y se puede rotar.
- Los recursos apilables (ramas, piedras) se apilan hasta un máximo por casilla.
- **Baúl de la cabaña**: almacenamiento grande pero fijo; obliga a planificar los viajes.
- Mejora: crafteando una **mochila de campaña** se pasa a 8×5 (recompensa de la especialidad de Acampada).
- Es en sí un mini-puzle: llevar lo justo para el requisito sin volver a la cabaña ahorra tiempo (y mejora el rango).

### 5.4 Crafteo
- Se hace en **estaciones** (mesa de trabajo, fogón, mesa de estudio), no desde el inventario.
- Recetas desbloqueadas por especialidad; se muestran en un **cuaderno de campo**.
- Crafteo instantáneo con animación corta (1–2 s); sin minijuego en el crafteo, el reto está en los puzles.

### 5.5 Tipos de puzle

| Tipo | Requisito | Cómo se juega |
|---|---|---|
| **Físico 3D** | Práctico | Manipular piezas en orden: pasar la cuerda por los puntos correctos, colocar la estructura de la fogata, tensar los vientos de la tienda. Errores = repetir el paso. |
| **Conocimiento** | Teórico | Identificar (árboles, hojas, señales), emparejar, ordenar pasos. Preguntas visuales en un tablero 3D, nunca exámenes de texto largos. |
| **Entorno** | Práctico | Usar lo crafteado en el mundo: tender una cuerda para cruzar un arroyo, iluminar el sendero con la fogata. |

---

## 6. Contenido de la beta

### 6.1 Mapa: "Campamento Los Pinos" (nombre provisional)
Una **isla elevada** (~160×160 m) rodeada de precipicio (si el jugador cae, reaparece en la plaza), construida a partir del boceto del mapa:
- **Meseta principal (10 m)** con la **plaza** circular en el centro: mástil, fogata, cabaña principal (baúl, rollo de cuerda) y dos cabañas de líderes, cada una con su mesa de equipo. Mesa de trabajo junto a la fogata.
- **Río**: nace al fondo a la izquierda, pasa bajo un **puente techado**, rodea la plaza, cruza bajo un **puente de tablas**, llena un **estanque** y cae en **cascada** a una **poza** del valle.
- **Colina boscosa** a la izquierda y **valle** abajo (bosque de la Estación Naturaleza, ramas, troncos, tocón con el hacha).
- **Terraza (18 m)** detrás de la plaza, a la que se sube por una rampa de madera: **área de agricultura** (bancales, pala y azada).
- **Acantilado alto (36 m)** con escalera de dos tramos (de frente, descanso, giro a la izquierda) y **mirador** arriba.
- Dos **pilares de roca**, camino en rampa de la meseta al valle, pradera con fibra y yesca.
- **Estación Recreativa** (activa): zona de nudos y área de acampada junto al río.
- **Estación Naturaleza** (activa): colina boscosa y valle con árboles identificables.
- **Otras estaciones** (bloqueadas, visibles con cartel "Próximamente"): Ciencia y salud, Artes y habilidades manuales, Habilidades domésticas, Actividades misioneras y comunitarias, Actividades profesionales, ADRA. **Actividades agrícolas** ya tiene su área física en la terraza (sin especialidad en la beta).

### 6.2 Especialidades de la beta

#### A) Nudos — *Actividades recreativas* · clase Amigo
| # | Requisito | Tipo | Detalle | Oro / Plata / Bronce |
|---|---|---|---|---|
| 1 | Conseguir cuerda | Crafteo | 3 fibras → 1 cuerda en la mesa de trabajo | 40 / 70 / 120 s |
| 2 | Partes de la cuerda | Conocimiento | Señalar chicote, firme y seno en una cuerda 3D | 20 / 40 / 60 s |
| 3 | Atar 4 nudos básicos | Físico | Llano, ballestrinque, as de guía, ocho: arrastrar el chicote por los puntos de paso | 60 / 100 / 160 s |
| 4 | Nudo en uso | Entorno | Usar el ballestrinque para fijar la cuerda y cruzar el arroyo | 30 / 60 / 90 s |

**Recompensa:** receta de *cuerda reforzada* + acceso al otro lado del arroyo.

#### B) Acampada y Fogatas — *Actividades recreativas* · clase Amigo (requiere Nudos)
| # | Requisito | Tipo | Detalle | Oro / Plata / Bronce |
|---|---|---|---|---|
| 1 | Elegir el sitio | Conocimiento | Escoger entre 4 zonas la correcta (plana, lejos del agua y de ramas secas) | 15 / 30 / 45 s |
| 2 | Armar la tienda | Físico | Colocar en orden: suelo, varillas, lona, estacas, vientos (con nudos de A) | 60 / 100 / 150 s |
| 3 | Preparar la fogata | Físico | Círculo de piedras → yesca → astillas → leña en "tipi" o "cabaña" | 50 / 80 / 120 s |
| 4 | Encender y apagar con seguridad | Físico | Encender; luego apagar con agua y remover hasta que no haya brasas | 30 / 50 / 80 s |
| 5 | Equipo personal | Almacenamiento | Llenar la mochila con la lista de equipo sin pasarse de espacio | 30 / 60 / 90 s |

**Recompensa:** *mochila de campaña* (8×5) y la fogata como punto de guardado.

#### C) Árboles — *Estudio de la naturaleza* · clase Amigo
| # | Requisito | Tipo | Detalle | Oro / Plata / Bronce |
|---|---|---|---|---|
| 1 | Bolsa de muestras | Crafteo | 2 fibras + 1 tela → bolsa | 30 / 60 / 90 s |
| 2 | Recoger hojas | Recolección | 5 hojas de 5 árboles distintos del sendero | 90 / 150 / 240 s |
| 3 | Identificar | Conocimiento | Emparejar hoja ↔ árbol ↔ nombre en la mesa de estudio | 40 / 70 / 110 s |
| 4 | Edad de un tronco | Conocimiento | Contar anillos en un tocón (zoom interactivo) | 20 / 40 / 60 s |

**Recompensa:** desbloquea el *herbario* (colección consultable en el cuaderno).

> Primeros auxilios (Ciencia y salud) queda como candidata para después de la beta.

### 6.4 Jugabilidad de cada requisito, paso a paso (v0.4)

**Reglas comunes de los puzles**
- Cada requisito se juega en **pasos** que se superan en orden; el HUD muestra "Paso 2/4" bajo el requisito activo.
- **Vista de puzle:** al interactuar con la estación del requisito la cámara se acerca a la mesa/objeto, aparece el cursor y el movimiento se bloquea. **Esc** sale sin perder los pasos ya superados (el cronómetro sigue corriendo).
- **Errores:** un error solo reinicia el paso actual, nunca el requisito. Tras **2 errores** en el mismo paso aparece una pista (resaltado del siguiente punto correcto). Sin vidas ni castigos más allá del tiempo (pilar "presión amable").
- El cronómetro empieza al abrir la vista de puzle por primera vez (`ReportStart`) y el requisito se cumple al superar el último paso (`ReportEvent`).
- Duración objetivo: que un jugador que no sabe nada consiga **bronce** y uno que lo practicó, **oro**; con el día de 5 min, cada requisito debería resolverse en 15–90 s.

#### A) Nudos — estación: *Mesa de nudos* (zona Recreativa, junto al río)
| # | Requisito | Pasos (niveles) | Mecánica | Error / pista |
|---|---|---|---|---|
| 1 | Conseguir cuerda | 1. Recoger 3 fibras · 2. Fabricar la cuerda en la mesa de trabajo | Recolección + crafteo (ya implementado) | — |
| 2 | Partes de la cuerda | 1. Señalar el **chicote** (extremo que trabaja) · 2. Señalar el **firme** (parte fija/larga) · 3. Señalar el **seno** (curva/lazo) | Una cuerda 3D sobre la mesa; el texto pide una parte y el jugador hace clic en ella. Al acertar se pinta del color de la parte y aparece su nombre | Clic en la parte equivocada: parpadeo rojo y se repite el paso. Pista: brilla la zona correcta |
| 3 | Atar 4 nudos básicos | 1. **Nudo llano** (unir dos cuerdas) · 2. **Ballestrinque** (a un poste) · 3. **As de guía** (lazo fijo) · 4. **Nudo ocho** (tope) | Por cada nudo se ve la cuerda y una serie de **puntos de paso numerados** (por encima / por debajo). El jugador arrastra el chicote con el ratón pasando por los puntos en orden; al soltar en el último, se tensa y el nudo se forma con una animación. Cada nudo nuevo tiene más puntos (4 → 5 → 6 → 6) | Pasar por un punto fuera de orden o por el lado equivocado (encima/debajo): la cuerda se suelta y vuelve al inicio del nudo. Pista: el siguiente punto pulsa |
| 4 | Nudo en uso | 1. Llevar la cuerda al **vado del arroyo** · 2. Atar un **ballestrinque** en el árbol de la orilla (versión corta del puzle 3) · 3. **Tensar** la cuerda (mantener clic hasta llenar la barra sin pasarse) · 4. **Cruzar** sujetándose de la cuerda | Puzle de entorno en el mundo; al terminar queda una cuerda tendida permanente y se abre el paso al otro lado (recompensa) | Tensar de más: la cuerda resbala y se repite el paso 3. Soltar la cuerda en el agua: vuelves a la orilla |

#### B) Acampada y Fogatas — zona de acampada junto al río (requiere Nudos)
| # | Requisito | Pasos (niveles) | Mecánica | Error / pista |
|---|---|---|---|---|
| 1 | Elegir el sitio | 1. Recorrer las **4 zonas marcadas** con banderines · 2. **Elegir** una (interactuar con su estaca) | Las zonas tienen pistas visibles: A junto al agua, B bajo ramas secas, C en pendiente, **D plana y despejada** (la correcta). Al elegir aparece por qué cada zona sirve o no | Zona incorrecta: un líder explica el problema ("aquí el agua puede subir de noche") y se vuelve a elegir. Pista tras 2 fallos: se resaltan los peligros |
| 2 | Armar la tienda | 1. **Suelo** (extender la lona base) · 2. **Varillas** (montar el armazón) · 3. **Lona** (cubrir) · 4. **Estacas** (clavar 4 con la pala/martillo: clic con buen ritmo) · 5. **Vientos** (atar 2 cuerdas con el nudo de Nudos y tensarlas) | Las piezas aparecen en el suelo; el jugador las coloca en orden sobre la parcela elegida. La tienda armada queda en el mundo | Pieza fuera de orden: no encaja y se avisa qué falta. Estaca torcida (ritmo fallado): se repite esa estaca |
| 3 | Preparar la fogata | 1. **Círculo de piedras** (colocar 6 piedras de la mochila) · 2. **Yesca** en el centro · 3. **Astillas** · 4. **Leña** en forma de **tipi** o **cabaña** (el jugador elige) | Piezas desde la mochila a los huecos marcados en el fogón | Orden incorrecto (p. ej. leña antes que yesca): la pieza se cae y se repite el paso |
| 4 | Encender y apagar con seguridad | 1. **Encender** con cerillos (proteger la llama del viento: mantener el cursor entre la llama y el viento unos segundos) · 2. **Mantener** el fuego (añadir astillas cuando baja) · 3. **Apagar con agua** (cantimplora llena del río) · 4. **Remover** las brasas (mover el cursor sobre los puntos rojos hasta que no quede ninguno) | Mini-juegos cortos encadenados en el fogón | Si se apaga al encender, se repite el paso 1. Si quedan brasas al terminar, el líder no da por cumplido el paso 4 |
| 5 | Equipo personal | 1. Leer la **lista de equipo** en el tablero · 2. **Reunir** los objetos (mapa, brújula, cantimplora, linterna, botiquín) · 3. **Que quepan** en la mochila 6×4 junto a lo que ya llevas | Puzle de almacenamiento con la mochila en cuadrícula (ya implementado como regla "tener objetos") | Si no caben, hay que reorganizar o dejar cosas en el baúl |

#### C) Árboles — Estación Naturaleza (colina boscosa y valle)
| # | Requisito | Pasos (niveles) | Mecánica | Error / pista |
|---|---|---|---|---|
| 1 | Bolsa de muestras | 1. Reunir 2 fibras y 1 tela · 2. Fabricar la bolsa | Recolección + crafteo (ya implementado) | — |
| 2 | Recoger hojas | 5 pasos, uno por especie: **pino, roble, abedul, sauce, arce** | Cinco árboles "de estudio" marcados con una cinta en el sendero; con la bolsa, [E] "Tomar hoja". Cada hoja ocupa 1 casilla y se guarda en la bolsa (no gasta mochila) | Solo una hoja por especie; las hojas del suelo no valen (se marchitan) |
| 3 | Identificar | 1–5. Para cada hoja: **emparejar hoja ↔ silueta del árbol ↔ nombre** en la *mesa de estudio* | Tablero 3D con tres columnas; arrastrar cada hoja a su silueta y su cartel de nombre | Pareja incorrecta: la ficha vuelve a su sitio. Pista: rasgos clave de la hoja (forma, borde) |
| 4 | Edad de un tronco | 1. Encontrar el **tocón de estudio** · 2. Hacer **zoom** · 3. **Contar los anillos** (clic en cada anillo oscuro; contador visible) · 4. Decir la edad | Zoom interactivo sobre el corte; cada clic marca un anillo | Clic fuera de un anillo no cuenta; si la edad final no coincide, se reinicia el conteo |

**Objetos y lugares nuevos que hacen falta en el mapa:** mesa de nudos (zona Recreativa), vado del arroyo con árbol de amarre, 4 parcelas de acampada con banderines, fogón de práctica, 5 árboles de estudio con cinta, mesa de estudio, tocón de estudio.

### 6.3 Recetas de la beta
| Resultado | Ingredientes | Estación |
|---|---|---|
| Cuerda | 3 fibra | Mesa de trabajo |
| Cuerda reforzada | 2 cuerda | Mesa de trabajo |
| Astillas | 1 rama seca | Mesa de trabajo |
| Hacha de mano | 1 piedra + 1 rama + 1 cuerda | Mesa de trabajo |
| Bolsa de muestras | 2 fibra + 1 tela | Mesa de trabajo |
| Antorcha | 1 rama + 1 yesca | Fogata |
| Mochila de campaña | 2 tela + 2 cuerda reforzada | Mesa de trabajo |

---

## 7. Progresión y recompensas
- **Banda virtual:** pantalla 3D donde se ven las insignias ganadas, con borde oro/plata/bronce.
- **Puntos de Campamento:** Oro 30 · Plata 20 · Bronce 10 por especialidad. 50 puntos → clase Compañero (fin de la beta).
- **Desbloqueos:** recetas, mejoras de mochila, zonas del mapa y nuevas especialidades.
- **Maestría:** barra de progreso por categoría (en la beta solo se muestra).

---

## 8. Controles y UI

### 8.1 Teclado y ratón
| Acción | Tecla |
|---|---|
| Moverse | WASD |
| Correr / Agacharse / Saltar | Shift / Ctrl / Espacio |
| Interactuar | E / clic izquierdo |
| Rotar pieza (mochila o puzle) | R / rueda |
| Mochila | Tab |
| Herramienta del acceso rápido | 1–5 / rueda (fuera de la mochila) |
| Cuaderno de campo (recetas, requisitos) | J |
| Banda de insignias | B |
| Pausa | Esc |

### 8.2 HUD
- Arriba a la izquierda: especialidad activa y checklist de requisitos.
- Arriba a la derecha: cronómetro del requisito con la marca del umbral siguiente (oro → plata…).
- Centro: punto de mira y texto de interacción.
- Abajo: 5 casillas de acceso rápido (herramientas).

---

## 9. Arte y audio
- **Low poly** con flat shading, paleta cálida (verdes de bosque, ocres de campamento, azul de río); iluminación de tarde con ciclo día/noche simplificado.
- Packs sugeridos de la Asset Store: un pack de naturaleza low poly (árboles, rocas, río), uno de campamento (tiendas, fogata, cabaña), uno de props (herramientas, cuerdas) y uno de UI.
- Las insignias son ilustraciones propias inspiradas en la forma redonda bordada, **sin reproducir el logotipo oficial** del club.
- Audio: ambiente de bosque, río y fuego; música acústica tranquila que acelera un poco cuando el cronómetro baja de plata.

---

## 10. Arquitectura técnica (Unity)

**Datos con ScriptableObjects:**
- `ItemData`: id, nombre, icono, forma en la cuadrícula, máximo por pila.
- `RecipeData`: ingredientes, resultado, estación.
- `CategoryData`: nombre, color, especialidades, clase requerida.
- `SpecialtyData`: categoría, requisitos, recompensas, prerrequisitos.
- `RequirementData`: tipo (Crafteo / Conocimiento / Físico / Entorno / Almacenamiento), umbrales de tiempo, referencia al prefab del puzle.

**Sistemas:**
- `PlayerController` (Input System + CharacterController) e `Interactor` (raycast + interfaz `IInteractable`).
- `GridInventory` (mochila y baúl comparten la clase).
- `CraftingStation`.
- `SpecialtyManager` (estado de especialidades, eventos de requisito completado).
- `PuzzleBase` (máquina de estados: Inactivo → En curso → Completado) con subclases por tipo de puzle.
- `RushTimer`.
- `SaveSystem` (JSON en `Application.persistentDataPath`).

---

## 11. Cronograma hacia la beta (3 semanas)

| Semana | Objetivo | Entregable | Estado |
|---|---|---|---|
| 1 | Base jugable | Proyecto URP, mapa en bruto con assets, controlador FPS, interacción, recolección, mochila en cuadrícula, baúl | ✅ Completada (más mapa definitivo y HUD; ver §13) |
| 2 | Contenido | Crafteo, SpecialtyManager, cronómetro, los 3 tipos de puzle, especialidades Nudos y Acampada | 🔄 En curso |
| 3 | Cierre | Tercera especialidad, banda/UI, guardado, sonido, pulido, build y prueba con 3–5 testers | ⏳ Pendiente |

**Recorte de emergencia:** si hay retraso, la beta sale con 2 especialidades y sin baúl.

---

## 12. Decisiones confirmadas, riesgos y preguntas abiertas

**Decisiones confirmadas (v0.3):**
- Ritmo: cronómetro por requisito con rangos oro/plata/bronce; la insignia nunca se pierde.
- Almacenamiento: mochila en cuadrícula 6×4 (8×5 con mejora) + baúl en la cabaña.
- Especialidades de la beta: Nudos, Acampada y Fogatas, Árboles.

**Decisiones confirmadas (v0.4):**
- Marco de 3 días de campamento con reloj de 5 min por día despierto, reportarse en la fogata desde las 21:00 y "llegó tarde" si no (§4.5).

**Riesgos y preguntas abiertas:**
- **Tiempo total vs. contenido:** 3 días × 5 min ≈ 15 min de juego, pero las especialidades estaban pensadas para 10–15 min cada una (3 especialidades, 13 requisitos). Habrá que acortar requisitos, ajustar los umbrales oro/plata/bronce al reloj del campamento o alargar el día (`CampClock.realSecondsPerDay`). Decidir al probar Nudos completa.
- **¿El cronómetro del requisito y el reloj del día son el mismo tiempo?** Propuesta: sí, el cronómetro mide segundos reales y sigue corriendo; dormir lo pausa.
- **¿Qué pasa si al final del día 3 faltan especialidades?** Propuesta: no se inviste de clase, pero el resumen muestra lo logrado y se puede volver a empezar.
- **Mochila en cuadrícula**: confirmar que divierte y no frustra; validar en la semana 1 con una prueba rápida.
- **Puzles físicos de nudos**: es la mecánica más arriesgada técnicamente; prototiparla primero (spline + puntos de paso).
- **Nombres y marca**: usar "Conquistadores" y los nombres de las especialidades como inspiración; pedir orientación al club o a la asociación local antes de publicar, y no usar logotipos oficiales sin permiso.
- **Contenido espiritual**: las especialidades reales incluyen requisitos espirituales. ¿Se incluyen en el juego (p. ej. una reflexión breve al recibir la insignia) y de qué forma?

---

## 13. Registro de avance

### Semana 1 — Base jugable ✅
**Previsto y hecho**
- Proyecto Unity 6 + URP; packs low poly integrados (materiales Standard convertidos a URP con *Specialties Rush → Convertir materiales Standard a URP*).
- `PlayerController` (caminar, correr con stamina, saltar, agacharse) e `Interactor` (rayo desde la cámara, alcance 4 m con ayuda de puntería para objetos pequeños; ya no hace falta agacharse para recoger).
- Recolección con `ResourceNode` (reaparición, herramienta requerida) y objetos únicos que se toman con [E].
- Mochila en cuadrícula 6×4 (`GridInventory` + `InventoryUI`: arrastrar, rotar con R, Shift+clic) y baúl de la cabaña 10×6.

**Hecho además (adelantado o nuevo)**
- **Mapa definitivo** a partir del boceto (ver §6.1), generado por código en `CampSceneBuilder` (*Specialties Rush → Construir escena Campamento (S1)*): terreno low poly en 36 trozos, río, estanque, cascada, poza, puentes, rampa, escalera de dos tramos con descanso, rellano apoyado en el acantilado, mirador, pilares.
- **Agua estilizada propia** (shader `SpecialtiesRush/Agua Estilizada`): color por profundidad, espuma de orilla, vetas de corriente, anillos en la poza y cascada animada con salpicaduras low poly.
- **Borde del mapa**: precipicio; al caer, `FallRespawn` devuelve al jugador a la plaza con un aviso.
- **Vegetación**: solo árboles y pasto Low Poly Wind (se mecen con el viento); pasto en matas con corte por distancia (LOD). Menú *Regenerar solo el pasto (escena abierta)* que respeta los cambios manuales.
- **Herramientas clavadas en su material** (hacha en tocón, pico en roca, pala en montículo, azada en surco) y **mesas de equipo** en las tres cabañas (ver §5.2). Cuerda con modelo propio.
- **Rocas grandes** que solo se pican con el pico (las piedras pequeñas siguen siendo libres).
- **Área de agricultura** en la terraza (bancales, cerca, cartel), base para la estación de Actividades agrícolas.
- **HUD** según §8.2: especialidad y requisitos (arriba izq.), cronómetro con medalla y tiempo para el siguiente umbral (arriba der.), mira y texto de interacción, avisos, 5 casillas de acceso rápido con las herramientas de la mochila (1–5 / rueda) y stamina. API lista para el `SpecialtyManager`: `ShowSpecialty`, `ClearSpecialty`, `SetTimer`, `HideTimer`.
- Cabañas a escala 1,55 para poder entrar; arreglo del suelo invisible en Play (sin static batching en mallas grandes).

### Semana 2 — Contenido 🔄
Orden de trabajo:
1. ✅ **Crafteo**: `RecipeData` (recetas de §6.3 en `Data/Recipes`), `RecipeBook` (desbloqueos), `Crafter` (nunca se pierde nada: si el resultado no cabe, se devuelven los ingredientes; evento `Crafted` para las especialidades), `CraftingStation` en la mesa de trabajo y en la fogata, y pantalla de recetas (tienes/necesitas en color, bloqueadas con su motivo, barra de 1–2 s). Mochila de campaña amplía la mochila a 8×5. Retazos de tela junto al baúl. Menú *Añadir crafteo a la escena abierta*.
2. ✅ **Especialidades**: `SpecialtyData` (en `Data/Specialties`; los requisitos van dentro del mismo asset en vez de un `RequirementData` aparte) con tres reglas de cumplimiento: *fabricar un objeto*, *tener objetos en la mochila* y *evento* (lo avisan los puzles con `SpecialtyManager.ReportEvent("nudos.partes")`, etc.). `SpecialtyManager`: una especialidad activa a la vez (se puede cambiar y se conserva lo hecho), prerequisitos (Acampada requiere Nudos), recetas que se desbloquean al aceptar (bolsa de muestras con Árboles) o al completar (cuerda reforzada con Nudos, mochila de campaña con Acampada), Puntos de Campamento (oro 30 / plata 20 / bronce 10) e **investidura** en el resumen final del campamento. **Tablero del Campamento** físico en la plaza y su pantalla (estado, requisitos con tiempos, recompensa, Aceptar/Retomar). Menú *Añadir especialidades a la escena abierta*.
3. ✅ **Cronómetro** (integrado en `SpecialtyManager`, sin clase `RushTimer` aparte): empieza al ponerse manos a la obra con el requisito (primera fibra, abrir la mesa de trabajo, o el aviso de inicio de un puzle), se pausa al dormir, medalla por requisito y rango de la insignia = promedio. Se ve en el HUD arriba a la derecha.
   - Ya se pueden completar de verdad: *Conseguir cuerda* (Nudos), *Equipo personal* (Acampada) y *Bolsa de muestras* (Árboles). El resto espera a sus puzles; mientras tanto, **F9** (solo editor) completa el requisito actual.
4. 🔄 (escrito, sin compilar ni probar todavía) Puzles base `PuzzleBase` + `PuzzleTable`; **Mesa de nudos** con *Partes de la cuerda* y *Atar 4 nudos* (§6.4). Menú *Añadir puzles de Nudos a la escena abierta*. Falta *Nudo en uso*.
   **Nudos** jugable de principio a fin: conseguir cuerda (crafteo), partes de la cuerda (conocimiento), 4 nudos (físico), nudo en uso (entorno).
5. **Acampada y Fogatas** jugable: elegir sitio, armar la tienda, preparar/encender/apagar la fogata, equipo personal (almacenamiento).

Añadido en esta semana (no estaba en el plan original):
- ✅ **Campamento de 3 días** (§4.5): `CampClock` (reloj, días, reportarse, dormir, llegó tarde, fin), `DayNightLighting` (luz, cielo, niebla y luces de noche), `CampfireReport` (libro de guardia en la fogata), 4 **carpas** frente a la fogata con la tuya marcada, reloj en el HUD, fundido a negro, mensaje de cada mañana y pantalla de fin del campamento. Menú *Añadir ciclo de campamento a la escena abierta*.
