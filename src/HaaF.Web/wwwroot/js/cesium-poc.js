let viewer;
let dotNetRef;

export function createViewer(elementId, dotNetObject) {
    dotNetRef = dotNetObject;
    Cesium.Ion.defaultAccessToken = "";

    const osm = new Cesium.OpenStreetMapImageryProvider({
        url: "https://tile.openstreetmap.org/",
        credit: "© OpenStreetMap contributors"
    });

    viewer = new Cesium.Viewer(elementId, {
        imageryProvider: osm,
        baseLayerPicker: false,
        geocoder: false,
        sceneModePicker: false,
        homeButton: true,
        navigationHelpButton: false,
        animation: false,
        timeline: false,
        infoBox: false,
        selectionIndicator: false,
        shouldAnimate: false,
        terrainProvider: new Cesium.EllipsoidTerrainProvider()
    });

    viewer.scene.globe.enableLighting = false;
    viewer.resolutionScale = 1;
    initializeSelection();
}

export function setEvents(events) {
    if (!viewer) return;

    viewer.entities.removeAll();
    let hasSupportedGeometry = false;

    for (const event of events ?? []) {
        for (const location of event.locations ?? []) {
            if (!location.geoJson) continue;

            let geoJson;
            try {
                geoJson = typeof location.geoJson === "string"
                    ? JSON.parse(location.geoJson)
                    : location.geoJson;
            } catch {
                continue;
            }

            const result = addGeometry(event, location, geoJson);
            hasSupportedGeometry ||= result;
        }
    }

    if (hasSupportedGeometry) {
        viewer.flyTo(viewer.entities, { duration: 1.25 });
    }
}

function addGeometry(event, location, geoJson) {
    const type = geoJson.type;

    if (type === "Point") {
        const coordinates = geoJson.coordinates;
        if (!validCoordinate(coordinates)) return false;
        viewer.entities.add({
            position: Cesium.Cartesian3.fromDegrees(coordinates[0], coordinates[1]),
            point: { pixelSize: 9, color: Cesium.Color.GOLD, outlineColor: Cesium.Color.WHITE, outlineWidth: 1 },
            label: { text: event.name, font: "14px sans-serif", pixelOffset: new Cesium.Cartesian2(10, -10) },
            properties: { eventId: event.eventId }
        });
        addUncertainty(location, coordinates);
        return true;
    }

    if (type === "Polygon") {
        const positions = outerRingPositions(geoJson.coordinates);
        if (!positions) return false;
        viewer.entities.add({
            polygon: { hierarchy: positions, material: Cesium.Color.GOLD.withAlpha(0.35), outline: true, outlineColor: Cesium.Color.WHITE },
            label: { text: event.name, font: "14px sans-serif", pixelOffset: new Cesium.Cartesian2(10, -10) },
            properties: { eventId: event.eventId }
        });
        return true;
    }

    if (type === "MultiPoint") {
        let count = 0;
        for (const coordinates of geoJson.coordinates ?? []) {
            if (!validCoordinate(coordinates)) continue;
            viewer.entities.add({
                position: Cesium.Cartesian3.fromDegrees(coordinates[0], coordinates[1]),
                point: { pixelSize: 8, color: Cesium.Color.GOLD, outlineColor: Cesium.Color.WHITE, outlineWidth: 1 },
                properties: { eventId: event.eventId }
            });
            addUncertainty(location, coordinates);
            count++;
        }
        if (count > 0) return true;
    }

    if (type === "MultiPolygon") {
        let count = 0;
        for (const polygon of geoJson.coordinates ?? []) {
            const positions = outerRingPositions(polygon);
            if (!positions) continue;
            viewer.entities.add({
                polygon: { hierarchy: positions, material: Cesium.Color.GOLD.withAlpha(0.35), outline: true, outlineColor: Cesium.Color.WHITE },
                properties: { eventId: event.eventId }
            });
            count++;
        }
        if (count > 0) return true;
    }

    return false;
}

function outerRingPositions(polygon) {
    const ring = polygon?.[0];
    if (!Array.isArray(ring) || ring.length < 3) return null;
    const degrees = ring.filter(validCoordinate).map(x => [x[0], x[1]]).flat();
    return degrees.length >= 6 ? Cesium.Cartesian3.fromDegreesArray(degrees) : null;
}

function validCoordinate(coordinate) {
    return Array.isArray(coordinate) && coordinate.length >= 2 &&
        Number.isFinite(coordinate[0]) && Number.isFinite(coordinate[1]) &&
        coordinate[0] >= -180 && coordinate[0] <= 180 &&
        coordinate[1] >= -90 && coordinate[1] <= 90;
}

function addUncertainty(location, coordinates) {
    if (!location.uncertaintyRadiusMeters || location.uncertaintyRadiusMeters <= 0) return;
    viewer.entities.add({
        position: Cesium.Cartesian3.fromDegrees(coordinates[0], coordinates[1]),
        ellipse: {
            semiMajorAxis: location.uncertaintyRadiusMeters,
            semiMinorAxis: location.uncertaintyRadiusMeters,
            material: Cesium.Color.CYAN.withAlpha(0.18),
            outline: true,
            outlineColor: Cesium.Color.CYAN.withAlpha(0.5)
        },
        properties: { eventId: location.locationId ?? "" }
    });
}

export function disposeViewer() {
    if (viewer) {
        viewer.destroy();
        viewer = null;
    }
    dotNetRef = null;
}

export async function initializeSelection() {
    if (!viewer) return;
    const handler = new Cesium.ScreenSpaceEventHandler(viewer.scene.canvas);
    handler.setInputAction(async movement => {
        const picked = viewer.scene.pick(movement.position);
        if (picked?.id?.properties?.eventId && dotNetRef) {
            await dotNetRef.invokeMethodAsync("SelectEventAsync", picked.id.properties.eventId.getValue());
        }
    }, Cesium.ScreenSpaceEventType.LEFT_CLICK);
}
