// Get player
const player = document.getElementById("player");

// Player position
let x = 30;
let y = 15;

// Movement settings
let speed = 3;
let velocityY = 0;
let gravity = 0.4;
let jumpPower = 5;

// Player state
let grounded = true;
let keys = {};

// Detect key presses
document.addEventListener("keydown", (event) => {
    keys[event.code] = true;
});

// Detect key releases
document.addEventListener("keyup", (event) => {
    keys[event.code] = false;
});

// Game loop
function update() {

    // Move left
    if (keys["KeyA"]) {
        x -= speed;
    }

    // Move right
    if (keys["KeyD"]) {
        x += speed;
    }

    // Jump
    if (keys["Space"] && grounded) {
        velocityY = jumpPower;
        grounded = false;
    }

    // Apply gravity
    velocityY -= gravity;
    y += velocityY;

    // Ground collision
    if (y <= 15) {
        y = 15;
        velocityY = 0;
        grounded = true;
    }

    // Update player position
    player.style.left = x + "px";
    player.style.bottom = y + "px";

    // Repeat game loop
    requestAnimationFrame(update);
}

// Start game
update();