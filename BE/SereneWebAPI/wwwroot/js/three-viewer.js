const CDN = {
    three: 'https://esm.sh/three@0.160.0',
    gltfLoader: 'https://esm.sh/three@0.160.0/examples/jsm/loaders/GLTFLoader.js',
    orbitControls: 'https://esm.sh/three@0.160.0/examples/jsm/controls/OrbitControls.js'
};

boot();

async function boot() {
    const viewers = document.querySelectorAll('[data-three-viewer]:not([data-three-ready])');
    if (!viewers.length) return;

    try {
        const [threeModule, loaderModule, controlsModule] = await Promise.all([
            import(CDN.three),
            import(CDN.gltfLoader),
            import(CDN.orbitControls)
        ]);

        viewers.forEach((viewer) => initViewer(
            viewer,
            threeModule,
            loaderModule.GLTFLoader,
            controlsModule.OrbitControls
        ));
    } catch (error) {
        viewers.forEach((viewer) => {
            viewer.dataset.threeReady = 'failed';
            const state = viewer.querySelector('[data-three-state]');
            setState(state, 'Khong tai duoc Three.js viewer. Kiem tra ket noi internet/CDN hoac chuyen Three.js ve local.');
        });
        console.error('Three.js viewer failed to load dependencies.', error);
    }
}

function initViewer(viewer, THREE, GLTFLoader, OrbitControls) {
    viewer.dataset.threeReady = 'true';

    const modelUrl = viewer.dataset.modelUrl;
    const host = viewer.querySelector('.three-viewer__canvas');
    const state = viewer.querySelector('[data-three-state]');
    const resetButton = viewer.querySelector('[data-three-reset]');

    if (!host || !modelUrl) {
        setState(state, 'Khong tim thay model 3D.');
        return;
    }

    const scene = new THREE.Scene();
    scene.background = new THREE.Color(0xf8fafc);

    const camera = new THREE.PerspectiveCamera(45, 1, 0.1, 1000);
    camera.position.set(0, 1.4, 3.2);

    const renderer = new THREE.WebGLRenderer({ antialias: true, alpha: true });
    renderer.setPixelRatio(Math.min(window.devicePixelRatio || 1, 2));
    host.appendChild(renderer.domElement);

    const controls = new OrbitControls(camera, renderer.domElement);
    controls.enableDamping = true;
    controls.dampingFactor = 0.08;
    controls.minDistance = 1.2;
    controls.maxDistance = 8;

    scene.add(new THREE.HemisphereLight(0xffffff, 0x94a3b8, 1.6));

    const keyLight = new THREE.DirectionalLight(0xffffff, 2.2);
    keyLight.position.set(3, 4, 5);
    scene.add(keyLight);

    const fillLight = new THREE.DirectionalLight(0xffffff, 0.8);
    fillLight.position.set(-4, 2, -2);
    scene.add(fillLight);

    let initialCamera = camera.position.clone();
    let initialTarget = controls.target.clone();

    loadModel(modelUrl, scene, camera, controls, THREE, GLTFLoader, state, (cameraPosition, target) => {
        initialCamera = cameraPosition;
        initialTarget = target;
    });

    resetButton?.addEventListener('click', () => {
        camera.position.copy(initialCamera);
        controls.target.copy(initialTarget);
        controls.update();
    });

    const resizeObserver = new ResizeObserver(() => resize(host, renderer, camera));
    resizeObserver.observe(host);
    resize(host, renderer, camera);

    function animate() {
        controls.update();
        renderer.render(scene, camera);
        window.requestAnimationFrame(animate);
    }

    animate();
}

async function loadModel(modelUrl, scene, camera, controls, THREE, GLTFLoader, state, setInitialView) {
    try {
        const response = await fetch(modelUrl, { method: 'GET', cache: 'no-store' });
        if (!response.ok) {
            setState(state, `Khong the tai model 3D (${response.status}). ModelUrl: ${modelUrl}`);
            return;
        }

        const buffer = await response.arrayBuffer();
        if (!buffer.byteLength) {
            setState(state, `File model 3D rong. ModelUrl: ${modelUrl}`);
            return;
        }

        const loader = new GLTFLoader();
        loader.parse(
            buffer,
            resolveBasePath(modelUrl),
            (gltf) => {
                const model = gltf.scene;
                scene.add(model);
                frameObject(model, camera, controls, THREE);
                setInitialView(camera.position.clone(), controls.target.clone());
                setState(state, '', true);
            },
            (error) => {
                console.error('Could not parse GLB model.', error);
                setState(state, `File GLB khong hop le hoac thieu asset phu. ModelUrl: ${modelUrl}`);
            }
        );
    } catch (error) {
        console.error('Could not fetch GLB model.', error);
        setState(state, `Khong the tai model 3D. Kiem tra ModelUrl/CORS. ModelUrl: ${modelUrl}`);
    }
}

function resolveBasePath(modelUrl) {
    try {
        return new URL('.', new URL(modelUrl, window.location.origin)).href;
    } catch {
        return '';
    }
}

function frameObject(object, camera, controls, THREE) {
    const box = new THREE.Box3().setFromObject(object);
    const size = box.getSize(new THREE.Vector3());
    const center = box.getCenter(new THREE.Vector3());
    const maxSize = Math.max(size.x, size.y, size.z) || 1;
    const distance = maxSize / (2 * Math.tan((camera.fov * Math.PI) / 360));

    object.position.sub(center);
    controls.target.set(0, 0, 0);
    camera.position.set(0, maxSize * 0.25, distance * 1.7);
    camera.near = Math.max(distance / 100, 0.01);
    camera.far = distance * 100;
    camera.updateProjectionMatrix();
    controls.update();
}

function resize(host, renderer, camera) {
    const width = Math.max(host.clientWidth, 1);
    const height = Math.max(host.clientHeight, 1);
    renderer.setSize(width, height, false);
    camera.aspect = width / height;
    camera.updateProjectionMatrix();
}

function setState(state, message, hidden = false) {
    if (!state) return;
    state.textContent = message;
    state.classList.toggle('is-hidden', hidden);
}
