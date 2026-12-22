// Low graphics' night: the same picture as night.gdshader, but the lights are worked out at the corners
// of a grid instead of at every pixel. The edges of the light are a little rougher.
shader_type canvas_item;

uniform float dark : hint_range(0.0, 1.0) = 0.0;
// Extra dark for a solar eclipse.
uniform float deep : hint_range(0.0, 1.0) = 0.0;
uniform int count = 0;
// x, y and radius of each light, in map units.
uniform vec3 lights[64];

varying float glow;

void vertex() {
	float lit = 0.0;
	for (int i = 0; i < count; i++) {
		float d = distance(VERTEX, lights[i].xy);
		lit = max(lit, 1.0 - smoothstep(lights[i].z - 14.0, lights[i].z + 14.0, d));
	}
	glow = lit;
}

void fragment() {
	vec3 night = mix(vec3(0.03, 0.05, 0.17), vec3(0.0, 0.0, 0.06), deep);
	vec3 lamp = vec3(1.0, 0.86, 0.36);
	COLOR = vec4(mix(night, lamp, glow), dark * mix(0.68 + 0.16 * deep, 0.12, glow));
}
