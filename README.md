<div align="center">

# 🔥 Simulacro de incendio en la FICCT

**Simulador de evacuación en primera persona desarrollado en Unity**

Segundo parcial · Programación Gráfica

[![Ver el video de demostración](https://img.youtube.com/vi/8Py5ILX7aC4/hqdefault.jpg)](https://youtu.be/8Py5ILX7aC4)

▶️ **[Ver la partida en YouTube](https://youtu.be/8Py5ILX7aC4)**

</div>

---

## 📖 Sobre el proyecto

Suena la alarma en la FICCT: el fuego se propaga, el humo quita vida y los derrumbes estorban el paso. Tu objetivo es encontrar a las seis personas atrapadas, guiarlas fuera del edificio y llegar con vida al punto de encuentro.

El proyecto amplía el simulacro de evacuación hecho en clase.

## ✨ Características

- 🏢 Edificio con planta baja abierta y 4 pisos, aulas numeradas, laboratorios, oficina del decanato, escaleras y patio.
- 🚶 23 personas con NavMesh: 17 evacúan solas y 6 esperan que las rescates.
- 🔥 23 focos de fuego que se encienden de forma progresiva.
- 🧯 2 extintores por piso, además del original.
- 🧱 Derrumbes que las personas rodean.
- 🚨 Luces de emergencia y señal hecha con Shader Graph.
- 🎯 Panel de misión que indica dónde está cada persona.

## 🎮 Controles

| Tecla | Acción |
|---|---|
| **W A S D** | Moverse |
| **Ratón** | Mirar |
| **Shift** | Correr |
| **C** (mantener) | Agacharse |
| **E** | Activar la alarma, recoger un extintor o guiar a una persona |
| **Clic izquierdo** (mantener) | Usar el extintor |
| **R** | Reiniciar el simulacro |

## 🎯 Misiones

### Principal: rescatar a las 6 personas

| Ubicación | Personas |
|---|---|
| Piso 1, oficina | 2 |
| Piso 2, aula 22 | 1 |
| Piso 2, aula 24 | 1 |
| Piso 3, aula 33 | 1 |
| Piso 4, aula 44 | 1 |

Acércate, apunta a la persona y pulsa **E** para que te siga hasta el punto de encuentro. El decano vale **100 puntos** y cada colaborador **10** (máximo 150).

### Misiones extra

- **Activar la alarma:** pulsa **E** en el pulsador cercano al inicio antes de que suene sola (5 segundos).
- **Usar el extintor:** apaga un foco de fuego.

## 🏆 Cómo ganar

Rescata a las 6 personas y llega con vida al punto de encuentro antes de **6 minutos**. La pantalla final muestra el tiempo, las personas a salvo, las misiones, el puntaje y el resultado, y permite reiniciar.

> 💡 **Consejos:** agáchate al cruzar el humo. Cada extintor dura 12 segundos; cuando se vacíe, busca otro.

## ✅ Requerimientos y dónde están implementados

Los scripts de la emergencia están en `Assets/Scripts/Emergencia/`.

| Requerimiento | Implementación | Estado |
|---|---|---|
| **1. Ambiente de la FICCT** | `Assets/Scenes/Escenario.unity`, generadores en `Assets/Editor/` y prefabs en `Assets/Prefabs/` | ⚠️ Parcial: faltan las dos salidas diferenciadas, una de emergencia |
| **2. Personas con NavMesh** | `PersonaEvacuando.cs`, `PersonaDesorientada.cs`, `Assets/Scripts/InteraccionPersonas.cs` | ✅ |
| **3. Misiones y resultados** | `GestorSimulacro.cs`, `PulsadorAlarma.cs`, `PersonaDesorientada.cs` | ✅ |
| **4.1 Extintor** | `ExtintorJugador.cs`, `Fuego.cs` | ⚠️ Parcial: falta distinguir fuegos grandes que no se apaguen |
| **4.2 Fuego y humo** | `Fuego.cs`, `HumoAmbiente.cs`, `SaludJugador.cs`, `DistribuidorEmergencia.cs` | ✅ |
| **4.3 Ruta bloqueada** | `BloqueoRuta.cs`, `DistribuidorEmergencia.cs`, `NavMeshObstacle` con *carve* | ✅ |
| **4.4 Señalización e iluminación** | `SenalEmergencia.cs`, `LucesAlarma.cs`, `Assets/Shaders/Shader_SenalEmergencia.shadergraph` | ✅ |

## 📦 Entregables

- [x] Repositorio Git con el proyecto de Unity
- [x] Ejecutable para Windows
- [x] README con controles, misiones y requerimientos
- [x] [Video de demostración](https://youtu.be/8Py5ILX7aC4)

## 🛠️ Cómo abrir el proyecto

1. Clona este repositorio.
2. Ábrelo desde Unity Hub.
3. Abre `Assets/Scenes/Escenario.unity` y pulsa **Play**.
